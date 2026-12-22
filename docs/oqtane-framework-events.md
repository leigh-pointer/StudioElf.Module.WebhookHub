# Oqtane Framework Events

## Verdict

Oqtane 11 exposes framework entity-change notifications through `SyncManager`,
`SyncEvent` and `IEventSubscriber`. StudioElf Webhook Hub can subscribe to these events,
persist them and later deliver them as webhooks.

This is feasible but constrained. Oqtane is not a general event bus:

- Events are synchronous and in-process.
- Events carry entity identifiers and an action, not an entity payload.
- Events are raised only where framework code explicitly calls `AddSyncEvent`.
- There is no durability, retry or cross-node distribution in the event mechanism itself.

A Hub subscriber must therefore persist events immediately and perform delivery outside
the originating operation. That matches the existing durable delivery pipeline.

## Mechanism

| Element | Location | Behaviour |
|---|---|---|
| `IEventSubscriber` | `Oqtane.Server/Infrastructure/Interfaces/IEventSubscriber.cs` | Single method: `void EntityChanged(SyncEvent syncEvent)` |
| `SyncEvent` | `Oqtane.Shared/Models/Sync.cs` | `TenantId`, `SiteId`, `EntityName`, `EntityId`, `Action`, `ModifiedOn`, computed `SiteKey` |
| `SyncEventActions` | `Oqtane.Shared/Shared/SyncEventActions.cs` | `Refresh`, `Reload` (client state), `Create`, `Update`, `Delete` (server entity changes) |
| `ISyncManager` / `SyncManager` | `Oqtane.Server/Infrastructure/SyncManager.cs` | Singleton. Builds the event and invokes `EntityChanged` synchronously on the calling thread |
| `EventDistributorHostedService` | `Oqtane.Server/Infrastructure/HostedServices/EventDistributorHostedService .cs` | Discovers subscriber types, caches their names, instantiates them from the root service provider and calls them for every event |

Additional action strings used by the framework: `Login`, `Logout` and `Download`.

Actions:

- `Create`, `Update`, `Delete` — framework entity changes.
- `Refresh`, `Reload` — client cache/page-state synchronisation. These are also the only
  actions retained in the in-memory sync list (for roughly one hour).
- `Login`, `Logout`, `Download` — authentication and file access signals raised with the
  same `SyncEvent` shape.

Entity names include `Alias`, `File`, `Folder`, `Language`, `Module`, `ModuleDefinition`,
`Notification`, `Page`, `PageModule`, `Profile`, `Role`, `Site`, `SiteGroup`,
`SiteGroupMember`, `Tenant`, `Theme`, `UrlMapping`, `User`, `UserRole`, `Visitor`, `Host`
and synthetic setting entities such as `SiteSetting` and `PageSetting`.

## Subscriber discovery

`EventDistributorHostedService` scans loaded assemblies for `IEventSubscriber`
implementations. An assembly is only scanned when its full name contains `oqtane`
(`Oqtane.Shared/Extensions/AssemblyExtensions.cs`). External module server assemblies use
the `*.Server.Oqtane` suffix, so this module's
`StudioElf.Module.WebhookHub.Server.Oqtane` assembly qualifies.

Subscriber types are not registered with dependency injection. A new instance is created
per event using `ActivatorUtilities.CreateInstance` against the root service provider.
Constructor dependencies must therefore be root-safe (singletons or transients); scoped
services should be resolved through `IServiceScopeFactory`.

The discovered type list is cached indefinitely. Installing or removing a subscriber
requires a process restart or cache eviction before discovery changes take effect.

## Constraints

- **Synchronous, in-request.** `SyncEvent` handlers run on the thread that raised the
  event, before the originating HTTP response or job completes. Handler latency adds to
  that operation.
- **Thin payload.** There is no serialized entity, previous values, user identity or
  correlation identifier. On `Delete`, the entity has already been removed. On `Update`,
  the subscriber must re-query if it needs current data.
- **No durability.** Create/Update/Delete events are broadcast and never stored. If the
  process stops after the mutation and before the subscriber persists, the notification
  is lost.
- **Global scope.** Every subscriber receives every event for every tenant and site in
  the process. Filtering by `TenantId`, `SiteId`, `EntityName` and `Action` is the
  subscriber's responsibility.
- **Single node.** `SyncManager` is an in-process singleton. Other application instances
  do not receive the event; they only see their own events.
- **Explicit raises only.** Repository writes and module internals do not raise events
  automatically. Framework controllers, managers, pages and jobs call `AddSyncEvent`
  explicitly. Modules must do the same for their own entities.
- **Exception handling.** The distributor catches and logs subscriber exceptions, so a
  failing subscriber normally does not fail the originating operation. The discovery
  scan itself is outside that guard.
- **Startup event.** The Host `Reload` event is raised before hosted services start and is
  not delivered to subscribers.

## Proposed bridge (not implemented)

This is a distinct integration workstream, sequenced after Phase 3 as the next planned
workstream. It is not part of the Phase 2 delivery pipeline or Phase 3 security work. The
following design is recorded for that workstream; no runtime code exists yet.

- Add `OqtaneEventSubscriber : IEventSubscriber` to the Hub server assembly.
- Capture actions: `Create`, `Update`, `Delete`, `Login`, `Logout`, `Download`.
- Ignore `Refresh`, `Reload` and events with `SiteId <= 0`.
- Publish a stable event type `oqtane.entity.changed` with schema version `1`.
- Payload is reference-only:

  ```json
  {
    "tenantId": 1,
    "siteId": 2,
    "entityName": "Page",
    "entityId": 42,
    "action": "Update",
    "occurredUtc": "2026-12-04T10:15:30Z"
  }
  ```

- Persist through a server ingestion service that accepts an explicit `SiteId` from the
  `SyncEvent`. The subscriber must not rely on the ambient `ITenantManager`, which is
  request-scoped.
- Await persistence inside `EntityChanged` so the event is durable before the framework
  operation returns. Do not perform external HTTP delivery in the handler.
- Log and swallow capture failures so framework operations are unaffected.
- Delivery remains the responsibility of the existing outbox, subscription matching,
  retry, signing and destination validation pipeline.

Module business events continue to use `IWebhookEventPublisher`. Framework event capture
is complementary: it observes platform entity changes, while the publishing contract
carries module-defined business events.

## Evidence

- `Oqtane.Server/Infrastructure/Interfaces/IEventSubscriber.cs`
- `Oqtane.Server/Infrastructure/SyncManager.cs`
- `Oqtane.Server/Infrastructure/HostedServices/EventDistributorHostedService .cs`
- `Oqtane.Server/Infrastructure/EventSubscribers/CacheInvalidationEventSubscriber.cs`
- `Oqtane.Shared/Models/Sync.cs`
- `Oqtane.Shared/Shared/SyncEventActions.cs`
- `Oqtane.Shared/Shared/EntityNames.cs`
- `Oqtane.Shared/Extensions/AssemblyExtensions.cs`
