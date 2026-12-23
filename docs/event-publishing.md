# Event Publishing and Capture

This document describes the event publishing and capture implementation of StudioElf
Webhook Hub: how an Oqtane module publishes a business event, how the event is validated
and persisted, and what is intentionally not implemented.

For developer onboarding see [developer-getting-started.md](developer-getting-started.md).
For naming and versioning see [event-naming.md](event-naming.md) and
[payload-design.md](payload-design.md). For testing see
[developer-testing.md](developer-testing.md) and [integration-examples.md](integration-examples.md).

## 1. Scope

Phase 1 implements:

- An independent publishing abstraction.
- Explicit event type registration.
- A standard event envelope.
- Event capture and persistence.
- Oqtane site context association and site-scoped reads.
- An example publisher.
- Automated tests.

Phase 1 does not implement external HTTP delivery, subscriptions, signing, retries,
background processing or administration. Those capabilities belong to later phases.

## 2. Project layout

| Project | Responsibility |
|---|---|
| `StudioElf.WebhookHub.Abstractions` | Publishing contract and event registration descriptor. No Oqtane or Hub dependency. |
| `StudioElf.Module.WebhookHub` | Oqtane module: registry, envelope factory, capture service, persistence. |
| `StudioElf.Module.WebhookHubExample` | Example business event and publisher. References only the abstractions. |
| `StudioElf.Module.WebhookHub.Tests` | Unit and persistence tests. |

A publishing module must reference only `StudioElf.WebhookHub.Abstractions`.

Referencing the abstractions package supplies contracts only. Publishing at runtime also
requires the Webhook Hub module to be installed so that an `IWebhookEventPublisher`
implementation is registered; otherwise dependency injection cannot resolve the publisher.

## 3. Publishing contract

```csharp
public interface IWebhookEventPublisher
{
    Task PublishAsync<TEvent>(
        TEvent eventData,
        CancellationToken cancellationToken = default)
        where TEvent : class;

    Task PublishAsync<TEvent>(
        TEvent eventData,
        WebhookEventPublishContext context,
        CancellationToken cancellationToken = default)
        where TEvent : class;
}
```

The second overload accepts an optional `ModuleId`. The originating site is never
supplied by a publisher; the Hub resolves it from the ambient Oqtane `ITenantManager`
so that site isolation cannot be bypassed.

Publishing is asynchronous and cancellation-aware. A failed publish throws:

- `InvalidOperationException` when the event type is not registered or no site context
  is available.
- `OperationCanceledException` when the cancellation token is cancelled.

## 4. Registering an event type

Event types are explicit. A module describes its event with a `WebhookEventRegistration`
and adds it to the application service collection during its Oqtane server startup:

```csharp
using StudioElf.WebhookHub.Abstractions;

public class ServerStartup : IServerStartup
{
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton(
            new WebhookEventRegistration(
                typeof(ContactCreatedEvent),
                "contact.created",
                1));
    }

    public void Configure(IApplicationBuilder app, IWebHostEnvironment env) { }

    public void ConfigureMvc(IMvcBuilder mvcBuilder) { }
}
```

The Hub consumes all registrations when it builds its singleton registry. Duplicate
payload types or duplicate event type names (case-insensitive) are configuration errors
and throw during startup.

Event type names are stable, dot-separated identifiers such as `contact.created`. Once
published they must not change. Payload schema changes should use a new
`SchemaVersion`.

## 5. Event envelope

| Property | Type | Notes |
|---|---|---|
| `EventId` | `Guid` | Generated per publish. Unique index in the database. |
| `EventType` | `string` | From the registration. |
| `OccurredUtc` | `DateTime` | `TimeProvider.GetUtcNow()`, stored and materialised as UTC. |
| `SiteId` | `int` | Ambient Oqtane site. Required. |
| `ModuleId` | `int?` | Optional publishing context. |
| `SchemaVersion` | `int` | From the registration. |
| `Payload` | `string` | JSON, camel-case property names (`JsonSerializerDefaults.Web`). |

## 6. Capture and persistence

`WebhookEventCaptureService` implements `IWebhookEventPublisher`:

1. Cancellation is checked before any work.
2. The payload is validated as non-null.
3. The CLR type is resolved through `IWebhookEventRegistry`.
4. The site is resolved through `ITenantManager.GetAlias()`.
5. The envelope is created and the payload serialised.
6. The event is persisted asynchronously through `IWebhookEventRepository`, passing the
   publisher's cancellation token to `SaveChangesAsync`.

Events are stored in `StudioElfWebhookHubEvent`. Reads are always scoped by `SiteId`.
The table intentionally stores the envelope and payload only; Phase 2 delivery state
(attempts, next attempt, last error, status) can be added without replacing the event
representation.

`OccurredUtc` uses an EF Core value converter so values materialised from providers that
lose `DateTimeKind` (such as SQLite) are returned as UTC.

## 7. Example publisher

`Example/ContactService.cs` demonstrates the integration:

```csharp
await _eventPublisher.PublishAsync(
    new ContactCreatedEvent
    {
        ContactId = contactId,
        Email = email
    },
    cancellationToken);
```

`ContactCreatedEventRegistration.Create()` supplies the descriptor a real module would
register during its server startup. The example references only
`StudioElf.WebhookHub.Abstractions`; it does not reference the Hub module, its
repositories or its persistence.

## 8. Tests

`StudioElf.Module.WebhookHub.Tests` covers:

- Registration, duplicate handling, discovery and schema versions.
- Envelope identity, UTC timestamps, context, payload serialisation and validation.
- Publishing, persistence, cancellation, invalid events and site isolation.
- Persistence through EF Core with SQLite, including the unique event identity index
  and site-scoped reads.
- Example publishing through the abstraction only.

Run the tests:

```text
dotnet test Tests/StudioElf.Module.WebhookHub.Tests.csproj
```

## 9. Known limitations

- No external delivery, subscriptions, signing or retries.
- Oqtane framework entity-change notifications (`SyncEvent`) are not captured in Phase 1.
  The verified mechanism, constraints and the implemented example bridge are documented
  in [oqtane-framework-events.md](oqtane-framework-events.md) and
  [oqtane-events-example.md](oqtane-events-example.md).
- No administration UI or delivery history.
- The example is an illustrative library, not an installable Oqtane module.
- Event capture persists in the publishing request; there is no background processing.
- Database integration tests use SQLite; the same EF Core model and migration are
  provider-agnostic and are exercised against the configured Oqtane database at
  runtime.
- Registration is process-local configuration; there is no cross-instance discovery.

## 10. Next phase

Phase 2 introduces the persistent outbox, endpoint and subscription management, an
asynchronous delivery engine, retry policies and delivery tracking. The Phase 1 event
representation is designed to be extended rather than replaced.
