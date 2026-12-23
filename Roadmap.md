# StudioElf Webhook Hub - Development Roadmap

## Overview

This roadmap describes the development of StudioElf Webhook Hub.

The project is developed incrementally, establishing a reusable event publishing foundation
before durable delivery, security and advanced integration capabilities.

Phases 1 to 4 are implemented, and the native Oqtane event integration is delivered as
Example E. Phase 5 remains planned.

**Current project status:** Phases 1 to 4 complete and native Oqtane events example
implemented (2026-12-22). Publishing, reliable delivery, security, administration,
developer experience and the installable Oqtane events example with independent receiver
are implemented. Local build, 320 automated tests, local package-feed verification and
example module package build pass; NuGet publication and GitHub Actions runs remain
pending external credentials and resolution of the GitHub account billing lock. Next:
Phase 5 advanced capabilities.

## Phase 1: Foundation - complete

**Objective:** Establish the project architecture and demonstrate independent event
publishing and initial event capture.

### Delivered

- GitHub repository and project documentation.
- Independent event publishing contract (`IWebhookEventPublisher`) in
  `StudioElf.WebhookHub.Abstractions`.
- Standard event envelope with unique identity, UTC occurrence timestamp, site and module
  context, schema version and JSON payload.
- Explicit event type registration through descriptors and the Hub event registry.
- Event capture service and durable event persistence (`StudioElfWebhookHubEvent`).
- Site context resolution and site-scoped reads.
- Illustrative example publisher library (not an installable Oqtane module).
- Automated unit and SQLite persistence tests.
- Developer documentation (`docs/event-publishing.md`).

**Outcome:** A working foundation demonstrating the separation between event publishers
and the Hub. Publishing at runtime requires the Webhook Hub module to be installed.

## Phase 2: Reliable webhook delivery - complete

**Objective:** Deliver captured events durably and asynchronously to configured endpoints.

### Delivered

- Delivery data model: webhook endpoints, subscriptions, deliveries and delivery attempts
  (`StudioElfWebhookHubEndpoint`, `StudioElfWebhookHubSubscription`,
  `StudioElfWebhookHubDelivery`, `StudioElfWebhookHubDeliveryAttempt`).
- Endpoint and subscription management services with validation, duplicate prevention and
  site isolation.
- Event-to-subscription matching and delivery record creation with destination URL
  snapshot.
- Atomic persistence of captured events and their initial delivery records in the Hub
  database. This is a durable Hub delivery queue, not a transactional outbox with the
  originating module's business transaction.
- Background delivery worker using Oqtane hosted service conventions, scope-per-cycle
  resolution and per-tenant processing.
- Atomic conditional lease claiming, lease-aware completion, expired-lease recovery and
  multi-instance safe processing.
- Response classification, bounded exponential backoff with deterministic jitter,
  Retry-After handling, maximum attempts, and delivery attempt history.
- Baseline outbound destination protection: HTTPS, prohibited IP ranges, DNS and
  connect-time validation, redirects disabled, proxy disabled.
- Basic administration UI and APIs for endpoints, subscriptions and delivery history.

### Acceptance criteria

- Events can be associated with one or more subscriptions.
- Delivery takes place outside the original publishing request.
- Pending and scheduled delivery work survives application restarts.
- Failed deliveries are retried with recorded attempts.
- Interrupted processing recovers through lease expiry.
- Concurrent workers do not claim the same active delivery.
- Duplicate deliveries can be identified through event identity.
- Site isolation is maintained throughout processing.

**Outcome:** A functioning webhook delivery infrastructure.

## Phase 3: Security and administration - complete

**Objective:** Provide secure endpoint management and operational administration.

### Delivered

- HMAC-SHA256 request signing over `<timestamp>.<exact body bytes>` with
  `X-Webhook-Id`, `X-Webhook-Timestamp` and `X-Webhook-Signature` headers; legacy
  `X-Webhook-Event-Id` retained.
- Receiver verification documentation with raw body handling, constant-time comparison,
  timestamp tolerance and duplicate EventId handling (`docs/hmac-verification.md`).
- 256-bit server-generated endpoint secrets, protected at rest with ASP.NET Core Data
  Protection (purpose `StudioElf.WebhookHub.EndpointSecret.v1`).
- One-time secret presentation, explicit generate and rotate actions, audit logging of
  generation/rotation without secret material.
- Single active secret per endpoint with immediate activation during rotation. Dual-secret
  overlap is not implemented.
- Destination security policy (`WebhookHub:Security`): HTTPS by default, port allow-list
  (443 always allowed), embedded credentials rejected, localhost rejected, prohibited IPv4
  and IPv6 ranges rejected, DNS and connect-time IP validation, redirects and proxy
  disabled.
- Capability permissions: View, Edit (compatibility fallback), ManageEndpoints,
  ManageSubscriptions, ViewDiagnostics, RetryDeliveries, ManageSecurity.
- Server-side permission enforcement, site isolation, diagnostics redaction and
  module-entity authorization on administrative APIs.
- Delivery history with event type, endpoint name, status, attempts, timestamps, filters
  and pagination; attempt detail with duration, HTTP status, failure category and
  sanitised error.
- Sanitised failure categories: Security, Configuration, Timeout, Network, HttpStatus,
  Unexpected.
- Manual retry for eligible Failed deliveries: conditional requeue, attempts and original
  EventId preserved, endpoint/secret/destination policy revalidated, audit event recorded.
- Administrative audit events through Oqtane `ILogManager` (no separate audit store).
- Migration `01.00.00.03` (`ProtectedSecret`, `LastFailureCategory`, `FailureCategory`).
- Security documentation (`docs/security.md`) covering key-ring persistence, multi-instance
  sharing, backup, recovery and known limitations.

### Acceptance criteria

- Requests can be authenticated by receiving systems.
- Secrets are not exposed through endpoint API responses, UI lists or logs.
- Unsafe endpoint destinations are rejected before any request is sent.
- Administrators manage endpoints and subscriptions within their permitted site.
- Delivery failures can be diagnosed without exposing sensitive information.
- Operational actions are permission-controlled and audited.

**Outcome:** A secure and manageable webhook infrastructure suitable for broader testing.

## Native Oqtane event integration - Example E complete

**Objective:** Let an administrator subscribe to native Oqtane entity events without every
module developer having to write publishing code.

Delivered as Example E in [Examples/OqtaneEvents/Make Oqtane Events Actionable.md](Examples/OqtaneEvents/Make%20Oqtane%20Events%20Actionable.md)
and documented in [docs/oqtane-events-example.md](docs/oqtane-events-example.md). The
example reuses the existing delivery pipeline, including outbox, subscription matching,
retry, signing and destination validation.

### Delivered

- Installable example module `StudioElf.Module.WebhookHub.OqtaneEvents` containing an
  `IEventSubscriber` bridge that publishes through `IWebhookEventPublisher`.
- Capture of `Create`, `Update`, `Delete`, `Login`, `Logout` and `Download` actions.
- Ignore `Refresh` and `Reload` actions.
- Reference-only `oqtane.framework.event` event (schema version 1) with tenant, site,
  entity, action and occurrence time.
- Subscription configuration for native events alongside module-published events.
- Independent receiver application `StudioElf.WebhookHub.EventReceiver` with HMAC
  verification, timestamp tolerance, EventId idempotency, execution history and sanitized
  diagnostics.
- Automated tests, module package build and runtime smoke validation.

### Acceptance criteria

- An administrator can subscribe to native Oqtane events after installing the example
  module, without writing code.
- Native events flow through the same delivery, signing, retry and attempt history as
  module-published events.
- Refresh/Reload noise is excluded.
- The native event bridge does not block or degrade the originating Oqtane operation.

**Outcome:** Webhook Hub demonstrates immediate usefulness for native Oqtane events while
retaining the module publishing contract for custom business events. Deliberate latency
and synchronous capture trade-offs are documented in `docs/oqtane-event-limitations.md`.

## Phase 4: Developer experience - complete

**Objective:** Make event publishing accessible to third-party Oqtane module developers.

### Delivered

- NuGet-ready `StudioElf.WebhookHub.Abstractions` package (MIT, semantic versioning,
  metadata, package README, no Hub/Oqtane/EF dependencies).
- Optional `StudioElf.WebhookHub.Testing` package with `RecordingWebhookEventPublisher`.
- Package verification script (`scripts/verify-packages.ps1`): packs both packages,
  validates metadata/contents/dependencies and compiles examples against a local feed.
- Release packaging workflow (`publish-packages.yml`) with optional NuGet publication
  when `NUGET_API_KEY` is configured.
- Event naming and schema versioning conventions (`docs/event-naming.md`) and payload
  design guidance (`docs/payload-design.md`).
- Optional descriptive registration metadata (display name, description, publisher),
  schema versions and metadata exposed in subscription administration through `types` API.
- Examples: minimal publisher, business module integration with multiple event types,
  receiver verification and idempotency helper; reusable integration template.
- Developer documentation: getting started, testing, integration examples, package
  reference and integration template; `CONTRIBUTING.md`.
- Administrative endpoint test action using existing transport, HMAC signing and
  destination validation, with sanitised diagnostics, audit and no delivery history
  mutation.

### Acceptance criteria

- Developers can integrate event publishing without referencing Hub internals.
- Documentation explains the publishing contract, payload structure, naming and versioning.
- Examples compile against the locally packed abstractions package.
- Compatibility and versioning expectations are documented.
- Developers can test publishers without installing Webhook Hub.
- Administrators can send a signed endpoint test request and inspect sanitised results.

**Outcome:** A reusable developer-facing event publishing capability for the Oqtane
ecosystem.

## Phase 5: Advanced capabilities - planned

**Objective:** Extend the Hub to support more complex integration scenarios.

Manual retry of failed deliveries is implemented in Phase 3. Broader replay and redelivery
across historical periods remains planned.

### Potential deliverables

- Advanced event filtering.
- Event transformation and mapping.
- Per-endpoint rate limiting.
- Delivery concurrency controls.
- Dead-letter event management.
- Event replay and redelivery across historical periods.
- Inbound webhook reception.
- External event ingestion.
- Integration templates.
- Additional delivery transports.
- Advanced monitoring and operational reporting.

### Acceptance criteria

Each capability will have its own requirements, security review and acceptance criteria
before implementation.

**Outcome:** An extensible integration platform capable of supporting more advanced
Oqtane integration scenarios.

## Development principles

The project follows these principles throughout all phases:

- Implement and test functionality incrementally.
- Keep publishing abstractions independent of Hub internals.
- Follow established Oqtane development conventions.
- Prioritise security and site isolation.
- Prefer durable processing over in-memory state.
- Avoid unnecessary dependencies.
- Maintain automated tests.
- Document significant architectural decisions.
- Keep implementation status transparent.

## Scope management

The roadmap is intentionally evolutionary.

The project does not attempt to implement every planned capability before publishing an
initial usable version.

Each phase establishes a working foundation for the next.

Features may be refined, reprioritised or deferred as implementation experience and
community feedback provide better insight into actual requirements.

## Current milestone

**Phase 4 and native Oqtane events example - complete**

Developer packages, conventions, examples, testing utilities and endpoint diagnostics are
implemented and verified locally, including local package-feed consumption. The native
Oqtane event integration is delivered as Example E. Next: Phase 5 advanced capabilities.

---

**StudioElf Webhook Hub**  
*Reliable event delivery for the Oqtane ecosystem.*
