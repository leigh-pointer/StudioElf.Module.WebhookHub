# Oqtane Event Subscriber

## Overview

`OqtaneFrameworkEventSubscriber` (in the example module Server project) implements
Oqtane's `IEventSubscriber` contract and translates supported `SyncEvent` actions into
Webhook Hub publishing requests.

Source: `Examples/OqtaneEvents/StudioElf.Module.WebhookHub.OqtaneEvents/Server/Subscribers/OqtaneFrameworkEventSubscriber.cs`

## Discovery and lifetime

- Oqtane's `EventDistributorHostedService` scans loaded Oqtane assemblies for
  `IEventSubscriber` implementations. The example server assembly is named
  `StudioElf.Module.WebhookHub.OqtaneEvents.Server.Oqtane`, so it is discovered
  automatically.
- No manual registration is performed in `ServerStartup`; the subscriber is created by
  Oqtane per event from the root service provider.
- The constructor injects `IServiceScopeFactory` and the process-wide
  `OqtaneEventsOptions` capture filter registered by `ServerStartup`.
- The subscriber list is cached by Oqtane for the process. Deploying or removing the
  subscriber requires a restart or cache eviction before discovery changes.

## Callback behaviour

Oqtane invokes `EntityChanged(SyncEvent)` synchronously on the originating operation's
thread. The subscriber:

1. Validates the event: non-null, capture enabled, `TenantId > 0`, `SiteId > 0`,
   non-empty `EntityName` and `Action`, a supported action (`Create`, `Update`, `Delete`,
   `Login`, `Logout`, `Download`), and an action/entity allowed by the capture filter.
   `Refresh`, `Reload`, unknown actions and filtered events are ignored before any scope
   or Hub call is created.
2. Creates a new `IServiceScope` from `IServiceScopeFactory`.
3. Resolves `ITenantManager` and sets the originating tenant and site on the isolated
   scope using `SetAlias(new Alias { TenantId, SiteId, AliasId = -1 })`. This does not
   mutate the originating request context.
4. Resolves `IWebhookEventPublisher` and resolves the tenant/site context used by the Hub.
5. Publishes an `OqtaneFrameworkEvent` payload and synchronously waits for capture to
   complete (`GetAwaiter().GetResult()`). This deliberate wait ensures persistence occurs
   before the framework operation returns. It adds database capture latency to the
   originating operation and must not be used for waiting on external HTTP delivery.
6. Logs success or failure through `ILogManager`. Exceptions are caught and logged; they
   are not rethrown, so a Hub failure does not break the originating Oqtane operation.

If the Hub is not installed, `IWebhookEventPublisher` cannot be resolved; the subscriber
logs a warning and returns without publishing.

## Boundaries

- No direct database access.
- No HTTP requests.
- No entity retrieval or serialization; only references from `SyncEvent` are published.
- No delivery queue, retry or signing implementation; those belong to Webhook Hub.
- No transactional guarantee with the originating Oqtane operation. Capture happens after
  the framework action raises the event; if the process fails between the action and
  capture, the event is not persisted.

## Registration

`ServerStartup.ConfigureServices` registers the capture options and event descriptor:

```csharp
services.AddSingleton(sp => OqtaneEventsOptions.FromConfiguration(sp.GetService<IConfigurationRoot>()));
services.AddSingleton(OqtaneFrameworkEventRegistration.Create());
```

The Hub event registry consumes all `WebhookEventRegistration` descriptors at startup.
The registered event type `oqtane.framework.event` (schema version 1) appears in
subscription administration.

## Capture filter

The subscriber reads process-wide options from the Oqtane server configuration section
`WebhookHub:OqtaneEvents` (Oqtane `appsettings.json` or environment variables). This is
capture-side filtering before Hub publishing; delivery selection remains a Hub
subscription concern.

| Setting | Environment variable | Default | Behaviour |
|---|---|---|---|
| `WebhookHub:OqtaneEvents:Enabled` | `WebhookHub__OqtaneEvents__Enabled` | `true` | `false` disables framework event capture completely. |
| `WebhookHub:OqtaneEvents:Actions` | `WebhookHub__OqtaneEvents__Actions` | all six supported actions | Allow-list of SyncEvent actions. Omitted or empty means all supported actions. |
| `WebhookHub:OqtaneEvents:Entities` | `WebhookHub__OqtaneEvents__Entities` | empty (all) | Allow-list of entity names. Omitted or empty means all entities. Supports synthetic setting entities such as `SiteSetting`, `PageSetting` and `UserSetting`. |

Matching is case-insensitive. JSON arrays and comma or semicolon separated values are
accepted:

```json
{
  "WebhookHub": {
    "OqtaneEvents": {
      "Enabled": true,
      "Actions": [ "Create", "Update", "Delete" ],
      "Entities": [ "Page", "PageModule" ]
    }
  }
}
```

```powershell
$env:WebhookHub__OqtaneEvents__Actions = "Create,Update,Delete"
$env:WebhookHub__OqtaneEvents__Entities = "Page,PageModule"
```

Filtered events return before creating a service scope or invoking Hub capture, avoiding
synchronous Hub persistence and event store growth. Options are read at startup; restart
Oqtane after changing configuration. All application instances must use the same
configuration because the subscriber is process-wide across tenants and sites. Module
instance settings are not used because they are site/module scoped.

## Tests

`Tests/OqtaneEventsExampleTests.cs` covers:

- Supported actions publish the expected reference payload with originating tenant/site.
- Unsupported actions (`Refresh`, `Reload`, unknown) are ignored.
- Disabled capture and action/entity allow-list filters ignore excluded events.
- Configuration parsing defaults, indexed values and comma/semicolon separated values.
- Startup registration of capture options and event descriptor.
- Invalid tenant, site or empty entity name are rejected.
- Publisher failures are logged and not propagated.
- Payload contains only reference properties.
- Registration identity and metadata.
- Integration with the real Hub capture service and subscription matcher persists the
  captured event and a matched delivery for the originating site.
- End-to-end subscriber capture, signed Hub transport and receiver verification.
