# Make Oqtane Events Actionable - Example Overview

This example bridges native Oqtane framework events into StudioElf Webhook Hub and
delivers them as signed HTTP webhooks to an independent receiver application.

Step-by-step setup: [Examples/OqtaneEvents/README.md](../Examples/OqtaneEvents/README.md).

Specification: [Examples/OqtaneEvents/Make Oqtane Events Actionable.md](../Examples/OqtaneEvents/Make%20Oqtane%20Events%20Actionable.md).

## Components

| Component | Location | Purpose |
|---|---|---|
| Example Oqtane module | `Examples/OqtaneEvents/StudioElf.Module.WebhookHub.OqtaneEvents/` | `IEventSubscriber` captures Oqtane `SyncEvent` actions and publishes them through `IWebhookEventPublisher` |
| Event receiver application | `Examples/OqtaneEvents/StudioElf.WebhookHub.EventReceiver/` | Independent ASP.NET Core app that verifies HMAC signatures, handles EventId idempotency, records executions and shows history |
| Receiver verification library | `Examples/Receiver/` | Reusable signature verifier and idempotency abstraction used by the receiver app |

The example module references only the public publishing abstractions and Oqtane framework
assemblies. It does not reference Hub repositories, persistence, delivery, signing or
administration internals.

## Event flow

1. Oqtane raises a `SyncEvent` for a supported action.
2. `OqtaneFrameworkEventSubscriber` receives it through `IEventSubscriber`.
3. The subscriber builds a reference-only `OqtaneFrameworkEvent` payload and publishes it
   through `IWebhookEventPublisher` as event type `oqtane.framework.event` (schema 1).
4. Webhook Hub captures the event and matches subscriptions for the originating site.
5. The existing durable delivery worker signs and sends the HTTP request.
6. The independent receiver verifies the HMAC signature and timestamp, applies EventId
   idempotency and records the execution.
7. Webhook Hub administration shows delivery status and attempt history; the receiver
   interface shows independent execution confirmation.

## Supported actions

`Create`, `Update`, `Delete`, `Login`, `Logout`, `Download`.

`Refresh` and `Reload` are ignored. See [oqtane-event-limitations.md](oqtane-event-limitations.md)
for framework event coverage and constraints.

## Documentation

- [Examples/OqtaneEvents/README.md](../Examples/OqtaneEvents/README.md) - getting started walkthrough
- [oqtane-event-subscriber.md](oqtane-event-subscriber.md)
- [oqtane-event-payload.md](oqtane-event-payload.md)
- [event-receiver.md](event-receiver.md)
- [oqtane-events-demo.md](oqtane-events-demo.md)
- [oqtane-event-limitations.md](oqtane-event-limitations.md)

## Build

```text
dotnet build Examples/OqtaneEvents/StudioElf.Module.WebhookHub.OqtaneEvents/Package/StudioElf.Module.WebhookHub.OqtaneEvents.Package.csproj
dotnet build Examples/OqtaneEvents/StudioElf.WebhookHub.EventReceiver/StudioElf.WebhookHub.EventReceiver.csproj
pwsh -NoProfile -File Examples/OqtaneEvents/StudioElf.Module.WebhookHub.OqtaneEvents/Package/build-package.ps1
```

The module package `StudioElf.Module.WebhookHub.OqtaneEvents.1.0.0.nupkg` can be uploaded
through Oqtane module management, or the Debug package build copies the module assemblies
to the development Oqtane server bin directory.
