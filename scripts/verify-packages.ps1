param(
    [string]$Version = "1.0.0"
)

$ErrorActionPreference = "Stop"
$repo = Split-Path -Parent $PSScriptRoot
$out = Join-Path ([IO.Path]::GetTempPath()) ("studioelf-webhookhub-packages-" + [Guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Path $out | Out-Null

function Assert-True {
    param([bool]$Condition, [string]$Message)
    if (-not $Condition) {
        throw $Message
    }
}

function Read-Nuspec {
    param([string]$PackagePath)
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $zip = [IO.Compression.ZipFile]::OpenRead($PackagePath)
    try {
        $entry = $zip.Entries | Where-Object { $_.FullName -like "*.nuspec" } | Select-Object -First 1
        Assert-True ($null -ne $entry) "Package $PackagePath has no nuspec."
        $reader = New-Object IO.StreamReader($entry.Open())
        try {
            return $reader.ReadToEnd()
        }
        finally {
            $reader.Dispose()
        }
    }
    finally {
        $zip.Dispose()
    }
}

function Assert-PackageContents {
    param([string]$PackagePath, [string]$ExpectedId, [string[]]$AllowedDependencies = @())
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $zip = [IO.Compression.ZipFile]::OpenRead($PackagePath)
    try {
        $names = $zip.Entries | ForEach-Object { $_.FullName }
        Assert-True ($names -contains "lib/net11.0/$ExpectedId.dll") "$ExpectedId package does not contain lib/net11.0/$ExpectedId.dll."
        Assert-True ($names -contains "README.md") "$ExpectedId package does not contain README.md."
    }
    finally {
        $zip.Dispose()
    }

    $nuspec = Read-Nuspec $PackagePath
    Assert-True ($nuspec -match "<id>$ExpectedId</id>") "$ExpectedId package id is missing."
    Assert-True ($nuspec -match "<version>$([Regex]::Escape($Version))</version>") "$ExpectedId package version is missing."
    Assert-True ($nuspec -match "MIT") "$ExpectedId package licence metadata is missing."
    Assert-True ($nuspec -match "github.com/leigh-pointer/StudioElf.Module.WebhookHub") "$ExpectedId repository metadata is missing."

    $dependencyBlock = [Regex]::Match($nuspec, '(?s)<dependencies>.*?</dependencies>').Value
    $dependencyIds = [Regex]::Matches($dependencyBlock, 'id="([^"]+)"') | ForEach-Object { $_.Groups[1].Value }
    foreach ($dependencyId in $dependencyIds) {
        Assert-True ($AllowedDependencies -contains $dependencyId) "$ExpectedId package has disallowed dependency '$dependencyId'."
    }
}

try {
    Write-Host "Packing packages version $Version into $out"

    & dotnet pack (Join-Path $repo "Abstractions\StudioElf.WebhookHub.Abstractions.csproj") -c Release -o $out --nologo -v q
    Assert-True ($LASTEXITCODE -eq 0) "Abstractions pack failed."

    & dotnet pack (Join-Path $repo "Testing\StudioElf.WebhookHub.Testing.csproj") -c Release -o $out --nologo -v q
    Assert-True ($LASTEXITCODE -eq 0) "Testing pack failed."

    $abstractions = Join-Path $out "StudioElf.WebhookHub.Abstractions.$Version.nupkg"
    $testing = Join-Path $out "StudioElf.WebhookHub.Testing.$Version.nupkg"
    Assert-True (Test-Path $abstractions) "Abstractions nupkg was not produced."
    Assert-True (Test-Path $testing) "Testing nupkg was not produced."

    Assert-PackageContents -PackagePath $abstractions -ExpectedId "StudioElf.WebhookHub.Abstractions"
    Assert-PackageContents -PackagePath $testing -ExpectedId "StudioElf.WebhookHub.Testing" -AllowedDependencies @("StudioElf.WebhookHub.Abstractions")

    $consumer = Join-Path $out "consumer"
    New-Item -ItemType Directory -Path $consumer | Out-Null

    $nugetConfig = @"
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <clear />
    <add key="local" value="$out" />
  </packageSources>
</configuration>
"@
    Set-Content -LiteralPath (Join-Path $consumer "nuget.config") -Value $nugetConfig -Encoding utf8NoBOM

    $project = @"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net11.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <OutputType>Exe</OutputType>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="StudioElf.WebhookHub.Abstractions" Version="$Version" />
    <PackageReference Include="StudioElf.WebhookHub.Testing" Version="$Version" />
  </ItemGroup>
  <ItemGroup>
    <Compile Include="$repo\Example\*.cs" />
    <Compile Include="$repo\Examples\Business\*.cs" />
    <Compile Include="$repo\Examples\Business\Events\*.cs" />
    <Compile Include="$repo\Examples\Receiver\*.cs" />
  </ItemGroup>
</Project>
"@
    Set-Content -LiteralPath (Join-Path $consumer "Consumer.csproj") -Value $project -Encoding utf8NoBOM

    $program = @"
using StudioElf.Module.WebhookHubExample;
using StudioElf.Module.WebhookHubExamples.Business;
using StudioElf.Module.WebhookHubExamples.Receiver;
using StudioElf.WebhookHub.Abstractions;
using StudioElf.WebhookHub.Testing;

var registration = ContactCreatedEventRegistration.Create();
var publisher = new RecordingWebhookEventPublisher();
var service = new ContactService(publisher);
await service.CreateContactAsync(1, "consumer@example.com");
var helpdesk = new HelpdeskTicketService(publisher, 2);
await helpdesk.CreateTicketAsync(10, "Consumer check");
var receiver = new WebhookReceiverExample("secret", new InMemoryWebhookIdempotencyStore());
Console.WriteLine(registration.EventType);
"@
    Set-Content -LiteralPath (Join-Path $consumer "Program.cs") -Value $program -Encoding utf8NoBOM

    & dotnet build (Join-Path $consumer "Consumer.csproj") -c Release --nologo -v q
    Assert-True ($LASTEXITCODE -eq 0) "Consumer project failed to build against the local package feed."

    Write-Host "Package verification succeeded."
}
finally {
    Remove-Item -Path $out -Recurse -Force -ErrorAction SilentlyContinue
}
