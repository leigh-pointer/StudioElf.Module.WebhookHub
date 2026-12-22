# Package Reference

## Packages

| Package ID | Version | Purpose | Dependencies |
|---|---|---|---|
| `StudioElf.WebhookHub.Abstractions` | 1.0.0 | Publishing contract and registration descriptor | None beyond .NET 11.0 |
| `StudioElf.WebhookHub.Testing` | 1.0.0 | Optional recording publisher for tests | `StudioElf.WebhookHub.Abstractions` |

Both packages target `net11.0` and carry MIT licence metadata.

## StudioElf.WebhookHub.Abstractions

Contains:

- `IWebhookEventPublisher`
- `WebhookEventPublishContext`
- `WebhookEventRegistration` (including optional display name, description and publisher metadata)

Does not contain Hub implementation code, Oqtane assemblies, Entity Framework Core,
ASP.NET Core hosting or Hub module dependencies.

### Install

From NuGet:

```text
dotnet add PackageReference StudioElf.WebhookHub.Abstractions --version 1.0.0
```

From a local feed:

```text
dotnet nuget add source C:\path\to\packages --name StudioElfLocal
dotnet add PackageReference StudioElf.WebhookHub.Abstractions --version 1.0.0
```

### Runtime requirement

Installing the abstractions package does not install the Webhook Hub runtime. An installed
StudioElf Webhook Hub module must register an `IWebhookEventPublisher` implementation.
Without the Hub, dependency injection cannot resolve the publisher.

## StudioElf.WebhookHub.Testing

Optional package for test projects. Contains `RecordingWebhookEventPublisher` and
`PublishedWebhookEvent`. No Oqtane or ASP.NET Core runtime is required.

```text
dotnet add PackageReference StudioElf.WebhookHub.Testing --version 1.0.0
```

## Versioning

Semantic versioning is used independently of the Hub module database migration version:

- Patch: compatible corrections and documentation updates.
- Minor: backwards-compatible public additions.
- Major: breaking public contract changes.

Existing publishing modules remain compatible within the documented major version.

## Build and release

Build and validate both packages locally:

```powershell
pwsh -NoProfile -File ./scripts/verify-packages.ps1
```

The script:

1. Packs both projects in Release configuration.
2. Validates package contents, metadata and dependency graph.
3. Rejects dependencies on Oqtane, Entity Framework Core or Hub module projects.
4. Creates a temporary consumer project against the local package feed and compiles the
   examples against the published abstractions package.

Manual pack:

```text
dotnet pack Abstractions/StudioElf.WebhookHub.Abstractions.csproj -c Release -o artifacts
dotnet pack Testing/StudioElf.WebhookHub.Testing.csproj -c Release -o artifacts
```

`.github/workflows/build.yml` runs package verification. `.github/workflows/publish-packages.yml`
runs on `phase-*` tags, published releases or manual dispatch, uploads package artifacts,
and publishes to NuGet.org when the `NUGET_API_KEY` secret is configured.
