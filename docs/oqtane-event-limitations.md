# Oqtane Event Limitations

## Framework event coverage

Oqtane raises `SyncEvent` notifications only where framework code explicitly calls
`ISyncManager.AddSyncEvent`. The example does not subscribe to every framework action and
does not instrument database writes.

### Supported actions

| Action | Typical source |
|---|---|
| `Create` | Framework entity controllers and managers |
| `Update` | Framework entity controllers and managers |
| `Delete` | Framework entity controllers and managers |
| `Login` | User authentication |
| `Logout` | Logout page and user controller |
| `Download` | File download page and file controller |

### Ignored actions

- `Refresh` and `Reload` are client cache and page-state synchronisation signals.
- Host events with `TenantId <= 0` or `SiteId <= 0` are ignored.
- Unknown or custom action strings are ignored.

### Entities that raise events

Framework entities that raise `SyncEvent` include Alias, File, Folder, Language, Module,
ModuleDefinition, Notification, Page, PageModule, Profile, Role, Setting, Site, SiteGroup,
SiteGroupMember, Theme, UrlMapping, User and UserRole. Setting events use synthetic names
such as `SiteSetting` or `PageSetting`, and `EntityId` is the setting identifier.

### Actions that may not raise events

- Direct repository or database writes by framework jobs or module code do not raise
  events automatically.
- Module entities do not raise framework events unless the module calls `AddSyncEvent`.
- The framework HtmlText module and the external module template raise no events.
- Events are raised inside framework controller and manager operations; availability can
  vary by Oqtane version and operation.

## Runtime constraints

- **Synchronous callback.** `EntityChanged` runs on the originating operation's thread.
  The subscriber waits synchronously for Hub capture to complete, adding database latency
  to the framework operation. External HTTP delivery remains asynchronous in the Hub
  worker.
- **No transactional guarantee.** Hub capture is not transactional with the originating
  Oqtane operation. A process failure after the framework action and before capture loses
  the event.
- **Subscriber failures.** The subscriber catches and logs exceptions so the originating
  operation is not broken. Oqtane does not retry a failed subscriber invocation.
- **No entity payload.** Only reference identifiers are published. Consumers that need
  entity data must query an authorised API or database using the identifier; the entity
  may already be deleted when a webhook is processed.
- **Discovery restart.** Oqtane caches subscriber type discovery. Deploying or removing
  the subscriber requires a process restart or cache eviction.
- **Process-local events.** `SyncManager` is in-process. Events raised on one application
  instance are not broadcast to subscribers on other instances.
- **Registration locality.** Event registration is process-local startup configuration;
  registrations are not synchronised dynamically across instances.
- **Ordering and duplicates.** Delivery is at-least-once. Consumers must be idempotent on
  `EventId`; ordering is not guaranteed.
- **No replay from Oqtane.** Oqtane does not retain `Create`/`Update`/`Delete` events; the
  Hub's captured event store is the durable record.

## Receiver limitations

- Execution history and idempotency storage are in-memory demonstration data and clear on
  restart.
- The receiver is not a production universal webhook endpoint.
- Webhook Hub destination policy requires a public HTTPS address; localhost and private
  addresses are rejected by default. A tunnel or public HTTPS deployment is required for a
  live demonstration.

## Example module scope

The example is a separate installable module under `Examples/OqtaneEvents`. It is not part
of the core Webhook Hub module. It reuses the existing Hub capture, subscription matching,
durable delivery queue, retry policy, HMAC signing and destination validation.
