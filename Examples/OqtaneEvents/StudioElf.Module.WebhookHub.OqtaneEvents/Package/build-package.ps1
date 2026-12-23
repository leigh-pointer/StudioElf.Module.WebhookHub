param(
    [string]$Configuration = "Release"
)

$ErrorActionPreference = "Stop"
$packageDir = $PSScriptRoot
$moduleDir = Split-Path -Parent $packageDir
$client = Join-Path $moduleDir "Client\StudioElf.Module.WebhookHub.OqtaneEvents.Client.csproj"
$server = Join-Path $moduleDir "Server\StudioElf.Module.WebhookHub.OqtaneEvents.Server.csproj"
$shared = Join-Path $moduleDir "Shared\StudioElf.Module.WebhookHub.OqtaneEvents.Shared.csproj"
$nuspec = Join-Path $packageDir "StudioElf.Module.WebhookHub.OqtaneEvents.nuspec"
$version = "1.0.0"
$output = Join-Path $packageDir "StudioElf.Module.WebhookHub.OqtaneEvents.$version.nupkg"
$stage = Join-Path ([IO.Path]::GetTempPath()) ("studioelf-oqtane-events-package-" + [Guid]::NewGuid().ToString("N"))

function Assert-True {
    param([bool]$Condition, [string]$Message)
    if (-not $Condition) { throw $Message }
}

try {
    & dotnet build $client -c $Configuration --nologo -v q
    Assert-True ($LASTEXITCODE -eq 0) "Client build failed."
    & dotnet build $server -c $Configuration --nologo -v q
    Assert-True ($LASTEXITCODE -eq 0) "Server build failed."
    & dotnet build $shared -c $Configuration --nologo -v q
    Assert-True ($LASTEXITCODE -eq 0) "Shared build failed."

    $lib = Join-Path $stage "lib\net11.0"
    New-Item -ItemType Directory -Path $lib -Force | Out-Null

    $files = @(
        (Join-Path $moduleDir "Client\bin\$Configuration\net11.0\StudioElf.Module.WebhookHub.OqtaneEvents.Client.Oqtane.dll"),
        (Join-Path $moduleDir "Server\bin\$Configuration\net11.0\StudioElf.Module.WebhookHub.OqtaneEvents.Server.Oqtane.dll"),
        (Join-Path $moduleDir "Shared\bin\$Configuration\net11.0\StudioElf.Module.WebhookHub.OqtaneEvents.Shared.Oqtane.dll"),
        (Join-Path $moduleDir "Server\bin\$Configuration\net11.0\StudioElf.WebhookHub.Abstractions.dll")
    )

    foreach ($file in $files) {
        Assert-True (Test-Path $file) "Missing build output: $file"
        Copy-Item -LiteralPath $file -Destination $lib
    }

    Copy-Item -LiteralPath $nuspec -Destination $stage
    if (Test-Path $output) { Remove-Item -LiteralPath $output -Force }

    Add-Type -AssemblyName System.IO.Compression.FileSystem
    [IO.Compression.ZipFile]::CreateFromDirectory($stage, $output)

    $zip = [IO.Compression.ZipFile]::OpenRead($output)
    try {
        $entries = $zip.Entries | ForEach-Object { $_.FullName }
        foreach ($name in @(
            "StudioElf.Module.WebhookHub.OqtaneEvents.nuspec",
            "lib/net11.0/StudioElf.Module.WebhookHub.OqtaneEvents.Client.Oqtane.dll",
            "lib/net11.0/StudioElf.Module.WebhookHub.OqtaneEvents.Server.Oqtane.dll",
            "lib/net11.0/StudioElf.Module.WebhookHub.OqtaneEvents.Shared.Oqtane.dll",
            "lib/net11.0/StudioElf.WebhookHub.Abstractions.dll")) {
            Assert-True ($entries -contains $name) "Package is missing $name."
        }
    }
    finally {
        $zip.Dispose()
    }

    Write-Host "Built $output"
}
finally {
    Remove-Item -Path $stage -Recurse -Force -ErrorAction SilentlyContinue
}
