# StudioElf Webhook Hub - Development Roadmap

## Overview

This roadmap describes the development of StudioElf Webhook Hub.

The project is developed incrementally, establishing a reusable event publishing foundation
before durable delivery, security and advanced integration capabilities.

Phases 1 to 3 are implemented. Phases 4 and 5 and the native Oqtane event integration
workstream remain planned.

**Current project status:** Phase 3 complete (2026-12-22). Reliable delivery,
HMAC-SHA256 signing, protected secrets and rotation, SSRF hardening, capability
permissions, diagnostics and manual retry are implemented. Local build and 258 automated
tests pass; GitHub Actions run verification remains pending resolution of the GitHub
account billing lock. Next: native Oqtane event integration.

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

## Native Oqtane event integration - next workstream

**Objective:** Let an administrator subscribe to native Oqtane entity events without every
module developer having to write publishing code.

This is a distinct integration workstream, sequenced after Phase 3. It reuses the existing
delivery pipeline, including outbox, subscription matching, retry, signing and destination
validation. It is not a prerequisite for Phase 4.

### Planned deliverables

- An `IEventSubscriber` bridge in the Hub server assembly.
- Capture of `Create`, `Update`, `Delete`, `Login`, `Logout` and `Download` actions.
- Ignore `Refresh` and `Reload` actions.
- A reference-only `oqtane.entity.changed` event with tenant, site, entity, action and
  occurrence time.
- Subscription configuration for native events alongside module-published events.
- Install-and-configure validation for a fresh Webhook Hub installation.

### Acceptance criteria

- An administrator can subscribe to native Oqtane events after installing Webhook Hub,
  without writing code.
- Native events flow through the same delivery, signing, retry and attempt history as
  module-published events.
- Refresh/Reload noise is excluded.
- The native event bridge does not block or degrade the originating Oqtane operation.

**Outcome:** Webhook Hub is useful immediately after installation, while retaining the
module publishing contract for custom business events.

## Phase 4: Developer experience - planned

**Objective:** Make event publishing accessible to third-party Oqtane module developers.

The publishing contract, example publisher library and event publishing documentation
from Phase 1 provide a foundation for this phase.

### Planned deliverables

- Package the reusable publishing abstractions for distribution.
- Provide additional module publishing examples.
- Establish formal event naming conventions and payload versioning guidance.
- Provide event discovery capabilities.
- Introduce testing utilities for publishers.
- Provide endpoint testing and diagnostics tooling.

### Acceptance criteria

- Developers can integrate event publishing without referencing Hub internals.
- Documentation explains the publishing contract and payload structure.
- Examples demonstrate the intended integration approach.
- Compatibility and versioning expectations are documented.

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

**Phase 3: Security and administration - complete**

HMAC-SHA256 request signing, protected endpoint secrets and rotation, outbound destination
security, capability permissions, delivery diagnostics and manual retry are implemented
and verified locally. The next workstream is native Oqtane event integration, followed by
Phase 4 developer experience.

---

**StudioElf Webhook Hub**  
*Reliable event delivery for the Oqtane ecosystem.*
