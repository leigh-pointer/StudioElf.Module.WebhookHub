# Contributing to StudioElf Webhook Hub

Contributions, suggestions and feedback are welcome. The project is maintainer-led.

## Getting started

1. Read the [README](README.md) and [Architecture](Architecture.md).
2. Follow [docs/developer-getting-started.md](docs/developer-getting-started.md) to build
   and test locally.
3. Check open issues before starting substantial work.

## Building and testing

Prerequisites and local build/test instructions are in the [README](README.md). Run:

```text
dotnet build StudioElf.Module.WebhookHub.slnx
dotnet test Tests/StudioElf.Module.WebhookHub.Tests.csproj
pwsh -NoProfile -File ./scripts/verify-packages.ps1
```

## Proposing changes

- Open an issue to discuss substantial changes before implementation.
- Keep pull requests focused on one concern.
- Add or update automated tests for new behaviour.
- Update documentation for user-visible or developer-facing changes.
- Security-sensitive changes to delivery, destination validation, signing, secrets or
  permissions require explicit security review notes and tests.
- Preserve compatibility with existing public contracts, or document breaking changes and
  versioning impact.
- Follow Oqtane module conventions: server-side permission enforcement, site isolation,
  UTC timestamps, async cancellation and module service boundaries.

## Security

- Never commit secrets, credentials, private keys or customer data.
- Report security concerns through the repository issue process without including
  exploit details or real secrets in public issues.

## Documentation

- Use ASCII punctuation in new source and documentation.
- Keep examples aligned with the public API and verified by tests or package validation.
- Distinguish implemented functionality from planned or deferred capabilities.

## Licence

Contributions are accepted under the MIT Licence.
