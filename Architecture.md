# StudioElf Webhook Hub - Architecture

## 1. Overview

StudioElf Webhook Hub is an independent open-source project intended to provide reusable event publishing and webhook delivery infrastructure for the Oqtane modular application platform.

The architecture separates the publication of events from their processing and delivery to external systems.

The central principle is:

**Modules publish events. The Hub manages delivery.**

An Oqtane module should be able to publish an event without needing to know which external systems consume it, how endpoints are configured, or how delivery is managed.

Webhook Hub provides the infrastructure to manage those responsibilities.

**Document status:** Target architecture; Phase 1 complete  
**Implementation status:** Phase 1 complete (2026-12-04); Phase 2 complete (2026-12-22): endpoints, subscriptions, durable deliveries, background HTTP delivery, retry and recovery, attempt history and basic administration UI. Native Oqtane event integration and Phase 3 security controls remain planned.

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

The publishing layer provides the contract through which modules publish events.

It is deliberately independent of the Webhook Hub implementation.

A publishing module should only need to understand:

- The publishing abstraction.
- The event it wants to publish.
- The expected event payload.

It should not need references to endpoint management, HTTP delivery, retry policies or Hub administration.

### 3.2 Event processing

The Hub receives published events and manages their processing.

Responsibilities include:

- Event registration and identification.
- Event envelope creation.
- Site context association.
- Event persistence.
- Subscription matching.
- Scheduling delivery work.

### 3.3 External delivery

The delivery layer is responsible for communicating with subscribed external systems.

Responsibilities include:

- HTTP request construction.
- Request signing and authentication.
- Delivery timeouts.
- Retry policies.
- Delivery status.
- Response handling.
- Diagnostics and audit history.

## 4. Conceptual architecture

```text
+--------------------------------------+
|          Oqtane Platform             |
|                                      |
|  Framework Events    Module Events   |
|          |                 |         |
+----------+-----------------+---------+
           |
           v
+--------------------------------------+
|       Event Publishing Contract      |
|                                      |
|       IWebhookEventPublisher         |
+------------------+-------------------+
                   |
                   v
+--------------------------------------+
|          Webhook Hub                |
|                                      |
|  Event Registry                      |
|  Event Capture                       |
|  Event Envelope                      |
|                                      |
+------------------+-------------------+
                   |
                   v
+--------------------------------------+
|          Persistent Outbox           |
|                                      |
|  Pending Events                      |
|  Processing State                    |
|  Delivery Attempts                   |
+------------------+-------------------+
                   |
                   v
+--------------------------------------+
|          Delivery Engine             |
|                                      |
|  Subscription Matching               |
|  Endpoint Validation                 |
|  Request Signing                     |
|  Retry Management                    |
+------------------+-------------------+
                   |
                   v
+--------------------------------------+
|          External Systems            |
|                                      |
|  CRM       ERP       Automation      |
|  APIs       Services  Applications   |
+--------------------------------------+
```

This represents the intended architecture. Individual components will be introduced incrementally as the project develops.

## 5. Event publishing contract

The publishing abstraction is a critical architectural boundary.

The proposed contract is:

```csharp
public interface IWebhookEventPublisher
{
    Task PublishAsync<TEvent>(
        TEvent eventData,
        CancellationToken cancellationToken = default)
        where TEvent : class;
}
```

The contract should remain independent of the Hub's internal implementation.

It must not expose:

- HTTP endpoint configuration.
- Authentication implementation.
- Delivery engine dependencies.
- Persistence implementation.
- Administration functionality.

This allows publishers to remain independent and provides flexibility for alternative event consumers or future infrastructure.

## 6. Event envelope

Published events will be represented by a standard envelope.

The proposed envelope contains:

| Property | Description |
|---|---|
| EventId | Unique identifier for the event |
| EventType | Registered event type |
| OccurredUtc | UTC timestamp of the original event |
| SiteId | Originating Oqtane site |
| ModuleId | Originating module, where applicable |
| SchemaVersion | Version of the event payload |
| Payload | Event-specific data |

The envelope provides a consistent structure regardless of the originating module.

Event payloads should be serialisable, versionable and independent of internal module database entities.

## 7. Event registration

The Hub will maintain an event registry describing the event types it can process.

Registration will provide a foundation for:

- Event discovery.
- Subscription configuration.
- Event type validation.
- Developer documentation.
- Future administration functionality.

The registry should distinguish between an event's technical identifier and its human-readable description.

## 8. Persistence and outbox

The intended delivery architecture uses a persistent event outbox.

Events must not depend on in-memory collections as their authoritative storage.

The outbox will retain:

- Event identity and type.
- Originating site.
- Event payload.
- Creation timestamp.
- Processing status.
- Delivery attempts.
- Next scheduled attempt.
- Last delivery error.

The outbox provides durability across application restarts and enables asynchronous delivery.

The persistence implementation will follow Oqtane conventions and must respect site-level data boundaries.

## 9. Delivery model

Delivery will be asynchronous and independent of the original publishing request.

The intended model is at-least-once delivery.

A delivery may be repeated when a destination fails or when the outcome of a request cannot be determined.

Consumers should therefore support idempotency.

Exactly-once delivery across independent external systems is not guaranteed.

The delivery engine will eventually support:

- Configurable timeouts.
- Retry policies.
- Exponential backoff.
- Maximum attempts.
- Concurrency limits.
- Recovery of interrupted processing.
- Delivery history.

## 10. Subscriptions and endpoints

Administrators will eventually be able to configure endpoints and associate them with registered event types.

A subscription will define which events are sent to which destination.

An endpoint will contain the destination configuration and its associated security settings.

One event may be delivered to multiple subscribed endpoints.

Subscription matching must always respect the originating Oqtane site.

## 11. Security architecture

Security is a foundational requirement.

Planned security controls include:

### Endpoint validation

- HTTPS required by default.
- Reject prohibited private and loopback destinations.
- Validate DNS resolution and resolved addresses.
- Prevent redirect-based validation bypasses.
- Protect against DNS rebinding and SSRF.

### Request authentication

- HMAC-SHA256 request signatures.
- Timestamp-based signature validation.
- Protected secret storage.
- Secret rotation.

### Platform security

- Oqtane permission-based administration.
- Site-level isolation.
- Server-side validation of all configuration.
- No exposure of endpoint secrets to client-side code.
- Avoid unnecessary logging of sensitive payload data.

## 12. Oqtane integration

The project will follow established Oqtane module conventions.

The implementation will respect:

- Client, Server and Shared responsibilities.
- Module lifecycle and service registration.
- Oqtane permissions.
- Site context.
- Established persistence patterns.
- Logging conventions.
- Background processing conventions.

Existing Oqtane event infrastructure has been evaluated. Oqtane 11 exposes framework entity-change notifications through `IEventSubscriber` and `SyncEvent` (`ISyncManager.EntityChanged`). The notifications are synchronous, in-process and carry entity identifiers rather than entity payloads. A Hub subscriber can capture them and persist them for later delivery; delivery remains a Phase 2 concern. See [docs/oqtane-framework-events.md](docs/oqtane-framework-events.md) for the verified behaviour, constraints and proposed bridge.

The existing subscription and distribution mechanism will be reused rather than replaced with a competing event system.

The publishing abstraction must remain independent of the Hub module.

## 13. Background processing

The delivery engine will use Oqtane-compatible hosted background processing.

It must not rely on the lifetime of an individual module request.

Processing must support:

- Cancellation.
- Controlled concurrency.
- Recovery after application restart.
- Safe handling of interrupted work.
- Durable state transitions.

The implementation must also account for multiple application instances and avoid simultaneous processing of the same delivery record.

## 14. Observability

The Hub will provide operational visibility into event processing and delivery.

Planned capabilities include:

- Event history.
- Delivery status.
- Attempt history.
- HTTP response information.
- Failure diagnostics.
- Manual retry.
- Operational health information.

Sensitive information, including authentication secrets and unnecessary payload data, must not be exposed in logs.

## 15. Extensibility

The architecture is intended to support independently developed modules.

New event publishers should not require changes to the Hub's internal implementation.

Future extension points may include:

- Additional event sources.
- Custom event filters.
- Event transformation.
- Alternative delivery transports.
- Integration templates.
- Inbound event ingestion.

These capabilities will be introduced only when justified by practical requirements.

## 16. Design principles

The following principles guide implementation decisions:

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

This document describes the intended architecture and will evolve as implementation progresses.

Architectural decisions will be documented where they materially affect compatibility, security, extensibility or operational behaviour.

The implementation may refine individual components while preserving the fundamental separation between publishing, processing and delivery.

## 18. Phase 1 implementation mapping

| Architecture concept | Phase 1 implementation |
|---|---|
| Publishing contract | `StudioElf.WebhookHub.Abstractions.IWebhookEventPublisher` |
| Event registration | `WebhookEventRegistration` descriptors plus `IWebhookEventRegistry` |
| Event envelope | `WebhookEventEnvelope` and `WebhookEventEnvelopeFactory` |
| Event capture | `WebhookEventCaptureService` |
| Event persistence | `StudioElfWebhookHubEvent` entity and `IWebhookEventRepository` |
| Site context | Resolved from `ITenantManager`; reads are site-scoped |
| Example publisher | `StudioElf.Module.WebhookHubExample` |

The publishing abstraction has no dependency on Oqtane or the Hub implementation. The
Hub persists captured events but does not yet perform subscription matching or external
delivery.

---

**StudioElf Webhook Hub**  
*Reliable event delivery for the Oqtane ecosystem.*