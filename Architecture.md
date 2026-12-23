# StudioElf Webhook Hub - Architecture

## 1. Overview

StudioElf Webhook Hub is an independent open-source project that provides reusable event
publishing and webhook delivery infrastructure for the Oqtane modular application
platform.

The architecture separates the publication of events from their processing and delivery to
external systems.

The central principle is:

**Modules publish events. The Hub manages delivery.**

An Oqtane module can publish an event without needing to know which external systems
consume it, how endpoints are configured or how delivery is managed. Webhook Hub manages
those responsibilities.

**Document status:** As-built architecture for Phases 1 to 4
**Implementation status:** Phases 1 to 4 complete and native Oqtane events example
(Example E) implemented (2026-12-22). Publishing, capture, durable delivery, retry and
recovery, security, administration, developer experience and the native Oqtane framework
event example are implemented. Phase 5 advanced capabilities remain planned.

Related documentation:

- [docs/developer-getting-started.md](docs/developer-getting-started.md)
- [docs/event-publishing.md](docs/event-publishing.md)
- [docs/event-naming.md](docs/event-naming.md)
- [docs/payload-design.md](docs/payload-design.md)
- [docs/developer-testing.md](docs/developer-testing.md)
- [docs/integration-examples.md](docs/integration-examples.md)
- [docs/package-reference.md](docs/package-reference.md)
- [docs/security.md](docs/security.md)
- [docs/hmac-verification.md](docs/hmac-verification.md)
- [docs/oqtane-framework-events.md](docs/oqtane-framework-events.md)
- [Examples/OqtaneEvents/Make Oqtane Events Actionable.md](Examples/OqtaneEvents/Make%20Oqtane%20Events%20Actionable.md) (Example E specification and verification)
- [docs/oqtane-events-example.md](docs/oqtane-events-example.md)
- [docs/oqtane-events-demo.md](docs/oqtane-events-demo.md)
- [docs/event-receiver.md](docs/event-receiver.md)

## 2. Architectural objectives

The architecture is designed around the following objectives:

- Provide a small, independent event publishing contract.
- Allow independently developed Oqtane modules to publish business events.
- Avoid coupling publishers to the Webhook Hub implementation.
- Support Oqtane framework and module-originated events.
- Provide durable event processing.
- Deliver events asynchronously to external endpoints.
- Support multiple subscribers for the same event.
- Provide secure and observable delivery.
- Respect Oqtane site isolation and permission boundaries.
- Allow future extension without requiring changes to existing publishers.

## 3. Architectural boundaries

The solution is divided into three principal responsibilities.

### 3.1 Event publishing

The publishing layer provides the contract through which modules publish events. It is
deliberately independent of the Webhook Hub implementation.

A publishing module only needs to understand:

- The publishing abstraction (`StudioElf.WebhookHub.Abstractions`).
- The event it wants to publish.
- The expected event payload.

It does not need references to endpoint management, HTTP delivery, retry policies,
signing secrets or Hub administration.

### 3.2 Event processing

The Hub receives published events and manages their processing. Responsibilities include:

- Event registration and identification.
- Event envelope creation.
- Site context association.
- Event persistence.
- Subscription matching.
- Delivery record creation.

### 3.3 External delivery

The delivery layer communicates with subscribed external systems. Responsibilities include:

- Lease-based claim and processing.
- HTTP request construction and timeout control.
- HMAC-SHA256 request signing.
- Destination validation.
- Response classification.
- Bounded exponential backoff and Retry-After handling.
- Delivery status and attempt history.
- Diagnostics and sanitised error categories.

## 4. Conceptual architecture

```text
+--------------------------------------+
|          Oqtane Platform             |
|                                      |
|  Framework Events    Module Events   |
|  (planned bridge)     (publisher)    |
+------------------+-------------------+
                   |
                   v
+--------------------------------------+
|       Event Publishing Contract      |
|       IWebhookEventPublisher         |
+------------------+-------------------+
                   |
                   v
+--------------------------------------+
|          Webhook Hub                 |
|  Event Registry | Event Capture      |
|  Event Envelope | Subscription Match |
+------------------+-------------------+
                   |
                   v
+--------------------------------------+
|  Durable Event Store and Delivery    |
|  Queue (Hub database)                |
|  Events | Deliveries | Attempts       |
+------------------+-------------------+
                   |
                   v
+--------------------------------------+
|          Delivery Worker             |
|  Claim + Lease | Signing | Timeout   |
|  Retry Policy  | Attempt History     |
|  Destination Policy + DNS Pin         |
+------------------+-------------------+
                   |
                   v
+--------------------------------------+
|          External Systems            |
|  CRM | ERP | Automation | APIs       |
+--------------------------------------+
```

The durable queue is persisted in the Hub database. It is not a transactional outbox with
the originating module's business transaction: atomicity between a publisher's business
operation and Hub event capture is not guaranteed. Captured events and their initial
delivery records are persisted atomically within the Hub database.

## 5. Event publishing contract

The contract lives in `StudioElf.WebhookHub.Abstractions`:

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

The optional context carries `ModuleId`. The originating site is never supplied by a
publisher; the Hub resolves it from the ambient Oqtane site context.

The contract does not expose HTTP endpoint configuration, authentication implementation,
delivery engine dependencies, persistence implementation or administration functionality.

## 6. Event envelope

Every published event is represented by a standard envelope:

| Property | Description |
|---|---|
| EventId | Unique GUID for the event |
| EventType | Registered event type name |
| OccurredUtc | UTC timestamp of the original event |
| SiteId | Originating Oqtane site |
| ModuleId | Originating module, where applicable |
| SchemaVersion | Payload schema version |
| Payload | Event-specific JSON data (camel-case properties) |

Payloads are serialisable, versionable and independent of internal module database
entities. `OccurredUtc` is stored and materialised as UTC.

## 7. Event registration

The Hub maintains an event registry (`IWebhookEventRegistry`).

- Modules register event types explicitly with `WebhookEventRegistration` descriptors
  added to the application service collection during module startup.
- Descriptors optionally carry a display name, description and publisher identifier.
  Metadata is informational only and is shown in subscription administration; it is not
  used for authorization.
- The Hub registry consumes descriptors at startup and provides lookup by payload CLR type
  and by event type name.
- Duplicate payload types or duplicate event type names throw deterministically.
- Event type names are stable identifiers. Payload changes use a new schema version.
- Registered event types are exposed in subscription administration.

## 8. Persistence

Persistence follows Oqtane module conventions using EF Core and a module
`DbContext` with provider-agnostic migrations.

| Table | Purpose |
|---|---|
| `StudioElfWebhookHub` | Template module instance record |
| `StudioElfWebhookHubEvent` | Captured event envelope and JSON payload |
| `StudioElfWebhookHubEndpoint` | Site-scoped destination, timeout, enabled state and protected secret |
| `StudioElfWebhookHubSubscription` | Site-scoped association of registered event type to endpoint |
| `StudioElfWebhookHubDelivery` | One event scheduled for one subscription, with status, attempts, lease and diagnostics |
| `StudioElfWebhookHubDeliveryAttempt` | Individual attempt history with status, duration, failure category and sanitised error |

Key constraints:

- Unique `(SiteId, WebhookEndpointId, EventType)` on subscriptions.
- Unique `(EventId, WebhookSubscriptionId)` on deliveries.
- Index on `(Status, NextAttemptUtc)` for worker claiming.
- Every administrative read and write is scoped by the ambient site.

Migrations: `01.00.00.00` baseline, `01.00.00.01` event table, `01.00.00.02` delivery
model, `01.00.00.03` endpoint secret and diagnostics columns.

## 9. Delivery model

Delivery is asynchronous and independent of the original publishing request.

- Model: at-least-once. Consumers should implement idempotency using EventId.
- Exactly-once delivery across independent external systems is not guaranteed.
- Captured events are matched to enabled subscriptions for the same site and event type.
  Each match creates one delivery record with a destination URL snapshot.
- Transient failures (network, timeout, 408, 429, 5xx) are retried with bounded
  exponential backoff and deterministic jitter.
- Permanent failures (other 4xx, 3xx redirects, invalid or prohibited destination,
  missing configuration) are not retried automatically.
- Retry-After (delta or HTTP date) is respected and capped at the maximum delay.
- Every completed attempt is recorded in the attempt table.
- Manual retry requeues eligible Failed deliveries without resetting attempt history.

Default retry configuration: 5 attempts, 30 second base delay, 3600 second maximum delay,
20 percent deterministic jitter, 600 second maximum endpoint timeout, 660 second lease.

## 10. Subscriptions and endpoints

Administrators configure endpoints and associate them with registered event types through
the module administration UI and administrative APIs.

- An endpoint defines name, URL, enabled state, timeout and a protected signing secret.
- A subscription associates an event type with an endpoint in the same site.
- One event may be delivered to multiple subscribed endpoints.
- Subscription matching always respects the originating Oqtane site.
- Pending deliveries retain their destination URL snapshot so later endpoint edits do not
  silently redirect queued deliveries.

## 11. Security architecture

Security is implemented as a foundational part of the Hub. Full detail is in
[docs/security.md](docs/security.md).

### Destination validation

- HTTPS enforced by default.
- Allowed destination ports enforced (port 443 always allowed; configurable).
- Embedded credentials and localhost destinations rejected.
- Private, loopback, link-local, carrier-grade NAT, multicast, reserved, documentation and
  benchmark IPv4 and IPv6 ranges rejected.
- DNS resolved and every address validated; connection uses a validated address through
  `SocketsHttpHandler.ConnectCallback`, preventing DNS rebinding.
- Automatic redirects and proxy use disabled; 3xx responses are permanent failures.
- Validation repeated for every delivery.

### Request authentication

- HMAC-SHA256 signature over `<timestamp>.<exact body bytes>`.
- Headers: `X-Webhook-Id`, `X-Webhook-Timestamp`, `X-Webhook-Signature`,
  `X-Webhook-Event-Id` (compatibility), `Content-Type: application/json`.
- Endpoint secrets: 256-bit server-generated, protected at rest with ASP.NET Core Data
  Protection, one-time presentation, explicit generation and rotation with immediate
  activation.
- Timestamp tolerance guidance for receivers (five minutes).

### Platform security

- Oqtane permission-based administration with capability permissions.
- Site-level isolation at service and repository boundaries.
- Server-side validation of configuration and destinations.
- Secrets excluded from API responses, serialization and logs.
- Sanitised diagnostics; no destination URLs or payloads in general logs.

## 12. Oqtane integration

The implementation follows established Oqtane module conventions:

- Client, Server and Shared responsibilities.
- `IServerStartup` and `IClientStartup` service registration.
- Oqtane permissions, tenant context and site isolation.
- Module DbContext, migrations and EntityBuilders.
- `ILogManager` for platform-aligned logging and audit events.
- Hosted service auto-registration for the background worker.

Existing Oqtane event infrastructure has been evaluated. Oqtane 11 exposes framework
entity-change notifications through `IEventSubscriber` and `SyncEvent`
(`ISyncManager.EntityChanged`). The notifications are synchronous, in-process and carry
entity identifiers rather than entity payloads. A subscriber can capture them and
publish them for later delivery through the existing pipeline. This is implemented as
Example E in `Examples/OqtaneEvents/StudioElf.Module.WebhookHub.OqtaneEvents`, with an
independent receiver application in `Examples/OqtaneEvents/StudioElf.WebhookHub.EventReceiver`.
See [docs/oqtane-framework-events.md](docs/oqtane-framework-events.md),
[docs/oqtane-events-example.md](docs/oqtane-events-example.md) and
[Examples/OqtaneEvents/Make Oqtane Events Actionable.md](Examples/OqtaneEvents/Make%20Oqtane%20Events%20Actionable.md).

The publishing abstraction remains independent of the Hub module.

## 13. Background processing

The delivery engine uses an Oqtane-compatible `BackgroundService`:

- One service scope per processing cycle.
- Tenant iteration using `ITenantRepository` and `ITenantManager.SetTenant`.
- Configurable poll interval and batch size per tenant.
- Sequential processing within a worker to bound concurrency.
- Atomic conditional claim per delivery using a unique lease ID and lease expiry.
- Multi-instance safety through conditional database updates rather than in-memory locks.
- Expired leases are reclaimable; stale workers cannot overwrite newer state.
- Graceful cancellation; interrupted work recovers through lease expiry.
- Per-tenant and per-cycle exceptions are logged and do not terminate the worker.

## 14. Observability

Implemented operational visibility includes:

- Delivery history with event type, endpoint name, status, attempts, timestamps and
  last HTTP status.
- Filtering by status and text search, with pagination.
- Attempt history with HTTP status, duration, success, failure category and sanitised
  error.
- Failure categories: Security, Configuration, Timeout, Network, HttpStatus, Unexpected.
- Manual retry of eligible failed deliveries.
- Administrative endpoint test requests that use the existing transport, HMAC signing and
  destination validation, send a reserved `studioelf.webhook.test` diagnostic event,
  return a sanitised result and do not create delivery records.
- Administrative audit events through Oqtane `ILogManager` for endpoint changes,
  subscription changes, secret generation/rotation, manual retry, endpoint tests and
  security validation failures.

Operational health endpoints and advanced monitoring remain planned. Sensitive
information, including secrets and unnecessary payload data, is not exposed in logs.

## 15. Extensibility

The architecture supports independently developed modules. New event publishers do not
require changes to the Hub's internal implementation.

Future extension points may include:

- Native Oqtane event bridge.
- Custom event filters.
- Event transformation.
- Alternative delivery transports.
- Integration templates.
- Inbound event ingestion.

These capabilities will be introduced only when justified by practical requirements.

## 16. Design principles

1. Publisher independence.
2. Separation of concerns.
3. Explicit contracts.
4. Durable processing.
5. At-least-once delivery.
6. Idempotent consumers.
7. Secure by design.
8. Oqtane platform alignment.
9. Site isolation.
10. Testability and maintainability.

## 17. Architecture evolution

This document describes the as-built architecture for Phases 1 to 3 and will be updated
as later phases are implemented.

Architectural decisions are documented where they materially affect compatibility,
security, extensibility or operational behaviour.

## 18. Implementation mapping

### Phase 1: Foundation

| Architecture concept | Implementation |
|---|---|
| Publishing contract | `StudioElf.WebhookHub.Abstractions.IWebhookEventPublisher` |
| Event registration | `WebhookEventRegistration` descriptors plus `IWebhookEventRegistry` |
| Event envelope | `WebhookEventEnvelope` and `WebhookEventEnvelopeFactory` |
| Event capture | `WebhookEventCaptureService` |
| Event persistence | `StudioElfWebhookHubEvent` and `IWebhookEventRepository` |
| Site context | Resolved from `ITenantManager`; reads are site-scoped |
| Example publisher | `StudioElf.Module.WebhookHubExample` (illustrative library) |

### Phase 2: Reliable delivery

| Architecture concept | Implementation |
|---|---|
| Delivery data model | `WebhookEndpoint`, `WebhookSubscription`, `WebhookDelivery`, `WebhookDeliveryAttempt` |
| Endpoint and subscription administration | `WebhookEndpointService`, `WebhookSubscriptionService`, controllers and client services |
| Matching and atomic creation | `WebhookSubscriptionMatcher`, `AddEventWithDeliveriesAsync` |
| Background worker | `WebhookDeliveryWorker` and `WebhookDeliveryProcessor` |
| Claiming and leases | `ClaimDeliveriesAsync`, `CompleteDeliveryAsync` |
| Response handling and retry | `WebhookResponseClassifier`, `WebhookRetryPolicy` |
| HTTP transport | `WebhookHttpTransport`, `WebhookHttpClient` |

### Phase 3: Security and administration

| Architecture concept | Implementation |
|---|---|
| Destination policy | `WebhookDestinationPolicy`, `WebhookSecurityOptions` |
| DNS and rebinding protection | `WebhookDestinationValidator`, `WebhookHttpClient.CreateHandler` |
| HMAC signing | `WebhookSignature`, `WebhookHttpTransport` |
| Secret generation and protection | `WebhookSecretGenerator`, `DataProtectionWebhookSecretProtector` |
| Secret rotation | `WebhookEndpointService.RotateSecretAsync` |
| Capability permissions | `WebhookHubPermissions`, `WebhookHubAuthorization` |
| Delivery diagnostics | Failure categories on delivery and attempt records; redaction without `ViewDiagnostics` |
| Manual retry | `WebhookDeliveryService.RetryDeliveryAsync`, `RequeueFailedDeliveryAsync` |
| Audit | Oqtane `ILogManager` security log events |
| Administration UI | `Client/Modules/StudioElf.Module.WebhookHub/Index.razor` |

### Phase 4: Developer experience

| Architecture concept | Implementation |
|---|---|
| Publishable abstractions | `StudioElf.WebhookHub.Abstractions` package with MIT metadata, package README and semantic versioning |
| Testing utilities | `StudioElf.WebhookHub.Testing` package with `RecordingWebhookEventPublisher` |
| Package verification | `scripts/verify-packages.ps1`, build workflow and `publish-packages.yml` |
| Event naming and payload guidance | `docs/event-naming.md`, `docs/payload-design.md` |
| Discovery metadata | Optional `WebhookEventRegistration` metadata, `IWebhookEventRegistry.GetRegistrations`, `types` API and subscription UI metadata display |
| Examples | `Example/`, `Examples/Business/`, `Examples/Receiver/`, `docs/integration-template.md` |
| Developer documentation | Getting started, testing, integration examples, package reference, HMAC verification and `CONTRIBUTING.md` |
| Endpoint diagnostics | `WebhookEndpointService.TestEndpointAsync`, `WebhookEndpointTestResult`, `WebhookDiagnosticTest` |

### Example E: Native Oqtane events

| Architecture concept | Implementation |
|---|---|
| Framework event subscriber | `OqtaneFrameworkEventSubscriber` in `Examples/OqtaneEvents/StudioElf.Module.WebhookHub.OqtaneEvents/Server/Subscribers` |
| Event registration | `OqtaneFrameworkEventRegistration` (`oqtane.framework.event`, schema version 1) |
| Event payload | `OqtaneFrameworkEvent` in the example Shared assembly |
| Independent receiver | `Examples/OqtaneEvents/StudioElf.WebhookHub.EventReceiver` with HMAC verification, idempotency, execution store and HTML history |
| Documentation | `docs/oqtane-events-example.md`, `docs/oqtane-event-subscriber.md`, `docs/oqtane-event-payload.md`, `docs/event-receiver.md`, `docs/oqtane-events-demo.md`, `docs/oqtane-event-limitations.md` |

## 19. Known gaps

- Dual-secret overlap during secret rotation is not implemented. One active secret is used
  with immediate activation.
- Per-endpoint last successful delivery and last failure summaries are not shown in the
  endpoint table; they are available through delivery history.
- Delivery history retention and cleanup are not implemented.
- The native Oqtane events example uses synchronous publication inside `EntityChanged`
  and an in-memory receiver execution store; trade-offs are documented in
  `docs/oqtane-event-limitations.md`.
- Administration UI responsive layout compiles with Bootstrap 5.3 classes but has not been
  verified through an automated browser walkthrough.
- NuGet.org publication of developer packages is not performed until a `NUGET_API_KEY`
  credential is configured; local package-feed verification passes.
- GitHub Actions run verification is pending resolution of the GitHub account billing lock.

---

**StudioElf Webhook Hub**  
*Reliable event delivery for the Oqtane ecosystem.*
