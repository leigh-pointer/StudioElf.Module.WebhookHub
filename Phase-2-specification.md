# StudioElf Webhook Hub - Phase 2 Specification

## Reliable Asynchronous Webhook Delivery

**Phase:** 2  
**Status:** Complete - Phase 2.5 complete (2026-12-22); local verification passed, GitHub Actions pending account billing resolution  
**Project:** StudioElf Webhook Hub  
**Target:** Oqtane 11 / .NET 11

---

## 1. Purpose

Phase 2 introduces reliable asynchronous delivery of captured events to external HTTP endpoints.

Phase 1 established the independent publishing abstraction, event envelope, registry, capture service and persistent event storage.

Phase 2 builds on that foundation to deliver events to configured subscribers without making external HTTP requests within the original publishing operation.

The central principle remains:

**Modules publish events. The Hub manages delivery.**

The publishing contract must remain independent of endpoint configuration, subscriptions, HTTP transport, retries and delivery management.

## 2. Objectives

Phase 2 will provide:

- Configurable webhook endpoints.
- Event subscriptions associated with endpoints.
- Automatic matching of published events to subscriptions.
- Durable delivery records.
- Background HTTP delivery.
- Delivery attempt history.
- Configurable request timeouts.
- Retry handling with exponential backoff.
- Recovery of interrupted processing.
- Site-level isolation.
- Basic endpoint and subscription administration.

The result must be a working end-to-end webhook delivery system.

## 3. Architectural decisions

### 3.1 Retain the Phase 1 event record

The existing `StudioElfWebhookHubEvent` table remains the authoritative captured event record.

Do not introduce a second event table containing a duplicate envelope.

The existing event record will be extended only where required for delivery processing.

### 3.2 Separate delivery records

Introduce a delivery entity representing one event being sent to one subscription.

Conceptual relationship:

- One event can match multiple subscriptions.
- Each matching subscription creates one delivery record.
- Each delivery record can have multiple delivery attempts.

A unique constraint must prevent duplicate delivery records for the same event and subscription.

### 3.3 Durable Hub delivery queue

The Hub will persist delivery work before attempting external HTTP communication.

The publishing operation must complete after the event and its initial delivery records have been persisted.

External HTTP delivery must never occur inside `IWebhookEventPublisher.PublishAsync`.

The delivery queue is durable within the Hub database. It is not a transactional outbox with the originating module's business transaction. Atomicity between a publisher's business operation and Hub event capture is not guaranteed.

### 3.4 At-least-once delivery

The delivery model will be at-least-once.

A request may be repeated when a timeout or connection failure leaves the outcome uncertain.

Every request must include the original `EventId` so that receiving systems can implement idempotency.

Exactly-once delivery is not guaranteed.

### 3.5 Site isolation

Every endpoint, subscription, delivery and attempt must retain its originating `SiteId`.

All management, retrieval, matching and processing operations must respect site boundaries.

Publisher-supplied `ModuleId` must not be used as an authorization identity.

## 4. Data model

### 4.1 WebhookEndpoint

Represents a configured external destination.

Proposed fields:

| Property | Purpose |
|---|---|
| WebhookEndpointId | Primary key |
| SiteId | Owning Oqtane site |
| Name | Human-readable endpoint name |
| Url | Destination URL |
| IsEnabled | Whether the endpoint accepts new deliveries |
| TimeoutSeconds | HTTP request timeout |
| CreatedOn | Creation timestamp |
| ModifiedOn | Last modification timestamp |

Endpoint configuration must be server-side and site-scoped.

Pending delivery records must retain their intended destination so that changing an endpoint URL does not silently redirect previously queued deliveries.

### 4.2 WebhookSubscription

Associates a registered event type with an endpoint.

Proposed fields:

| Property | Purpose |
|---|---|
| WebhookSubscriptionId | Primary key |
| SiteId | Owning Oqtane site |
| WebhookEndpointId | Associated endpoint |
| EventType | Registered event type |
| IsEnabled | Whether the subscription is active |
| CreatedOn | Creation timestamp |
| ModifiedOn | Last modification timestamp |

A unique constraint should prevent duplicate active subscriptions for the same site, endpoint and event type.

Subscriptions may only reference event types registered with the Hub.

### 4.3 WebhookDelivery

Represents one scheduled delivery.

Proposed fields:

| Property | Purpose |
|---|---|
| WebhookDeliveryId | Primary key |
| SiteId | Owning Oqtane site |
| EventId | Original event identity |
| WebhookSubscriptionId | Matching subscription |
| DestinationUrl | Destination snapshot |
| Status | Current delivery state |
| AttemptCount | Number of attempts |
| NextAttemptUtc | Earliest next attempt |
| LastAttemptUtc | Most recent attempt |
| CompletedUtc | Successful completion timestamp |
| LeaseUntilUtc | Processing lease expiry |
| LeaseId | Unique processing ownership token |
| LastStatusCode | Most recent HTTP status |
| LastError | Sanitised failure information |
| CreatedOn | Delivery creation timestamp |
| ModifiedOn | Last state change |

Unique constraint:

`EventId + WebhookSubscriptionId`

### 4.4 WebhookDeliveryAttempt

Records individual HTTP attempts.

Proposed fields:

| Property | Purpose |
|---|---|
| WebhookDeliveryAttemptId | Primary key |
| WebhookDeliveryId | Parent delivery |
| AttemptNumber | Sequential attempt number |
| StartedUtc | Attempt start |
| CompletedUtc | Attempt completion |
| DurationMilliseconds | Request duration |
| HttpStatusCode | Response status, when available |
| Success | Whether the attempt succeeded |
| Error | Sanitised error information |

Attempt history must not contain endpoint secrets or unnecessary sensitive payload data.

## 5. Delivery lifecycle

The proposed state machine is:

- **Pending:** Delivery has been persisted and is waiting for processing.
- **Processing:** A worker has claimed the delivery.
- **Succeeded:** The endpoint returned a successful response.
- **RetryScheduled:** The attempt failed but another attempt is permitted.
- **Failed:** The delivery reached a permanent failure or exhausted its retry allowance.

A delivery must not remain permanently in Processing after a worker crash.

Expired processing leases must make the delivery eligible for recovery.

State transitions must be validated and persisted.

## 6. Event matching and delivery creation

When an event is captured:

1. Resolve the originating site using the existing Oqtane tenant context.
2. Validate the registered event type.
3. Create the event envelope.
4. Find enabled subscriptions for the same site and event type.
5. Create one delivery record for each matching subscription.
6. Persist the event and delivery records atomically within the Hub database transaction.
7. Return from the publishing operation.

If no subscriptions match, the event is still persisted successfully.

If delivery records cannot be persisted, event capture must fail rather than report successful scheduling of work that does not exist.

Subscription matching and delivery creation must be covered by integration tests.

## 7. Background delivery engine

Introduce a background processing service compatible with Oqtane's hosted service conventions.

The worker must:

- Discover pending deliveries.
- Claim work safely.
- Load the associated event payload.
- Construct the HTTP request.
- Apply the configured timeout.
- Send the request.
- Record the result.
- Update the delivery state.
- Schedule retries when appropriate.

The worker must not depend on an HTTP request, user session or module UI lifetime.

### 7.1 Concurrency and recovery

The implementation must account for multiple application instances.

A delivery must not be processed simultaneously by two workers under normal operation.

Use durable processing leases and an atomic claim mechanism.

A worker must only update a delivery when it still owns the corresponding lease.

Expired leases must allow interrupted deliveries to be recovered.

The claim implementation must be validated against the database providers supported by Oqtane. Do not assume that a locking approach supported by one database provider works identically on every provider.

## 8. HTTP delivery behaviour

The initial transport is HTTP POST with a JSON body containing the event envelope.

The request must include:

- `Content-Type: application/json`
- Original `EventId` as an idempotency identifier.
- Original event type.
- Original occurrence timestamp.
- Original site identity.
- Schema version.
- Event payload.

The HTTP client must use the standard .NET HTTP client factory and appropriate connection management.

The implementation must not create a new unmanaged HTTP client for every request.

### 8.1 Response handling

Initial response classification:

| Response | Behaviour |
|---|---|
| 2xx | Success |
| 408 | Retry |
| 429 | Retry, respecting Retry-After where possible |
| 5xx | Retry |
| Other 4xx | Permanent failure |
| Connection failure | Retry |
| Timeout | Retry |
| Cancellation during application shutdown | Release or recover through lease expiry |

The final implementation must define how redirects are handled. Redirects must not bypass destination validation.

## 9. Retry policy

Implement bounded exponential backoff.

Requirements:

- Configurable maximum attempts.
- Exponential delay between attempts.
- Maximum delay limit.
- Jitter to reduce synchronised retry traffic.
- Respect `Retry-After` when supplied.
- Persist the next scheduled attempt.
- Stop retrying after the configured limit.
- Record every attempt.

Retry decisions must be deterministic and independently testable.

Initial retry settings should be conservative defaults, not a large configuration interface.

## 10. Security requirements

Although broader security and signing are planned for Phase 3, outbound HTTP delivery cannot be introduced without baseline destination protection.

Before external delivery is enabled:

- Require HTTPS by default.
- Reject loopback, private, link-local, multicast and other prohibited destinations.
- Validate resolved IP addresses, not just URL text.
- Prevent redirect-based validation bypasses.
- Address DNS rebinding.
- Apply strict request timeouts.
- Prevent endpoint configuration from being used to access internal infrastructure.
- Avoid exposing secrets or sensitive payload data in logs.

The destination validation design must be reviewed before implementing live outbound delivery.

HMAC signing, timestamp verification, secret rotation and advanced endpoint security remain Phase 3 deliverables.

## 11. Basic administration

Phase 2 requires sufficient administration to configure and use the delivery system.

Provide basic Oqtane module functionality for:

- Creating and editing endpoints.
- Enabling and disabling endpoints.
- Creating and editing subscriptions.
- Associating registered event types with endpoints.
- Viewing basic delivery status.

All operations must use Oqtane permissions and site-aware server-side validation.

An advanced operational dashboard, detailed diagnostics and manual retry interface are not required for the initial Phase 2 milestone.

## 12. Testing requirements

Automated tests must cover the following areas.

### Endpoint and subscription management

- Endpoint creation and validation.
- Endpoint site isolation.
- Subscription creation.
- Event type validation.
- Duplicate subscription prevention.
- Disabled endpoint and subscription behaviour.

### Event matching and scheduling

- Matching event types to subscriptions.
- Multiple subscriptions for one event.
- No matching subscriptions.
- Event and delivery persistence.
- Atomic persistence failure handling.
- Duplicate delivery prevention.
- Site isolation.

### Delivery processing

- Successful HTTP delivery.
- Request envelope correctness.
- Idempotency identifier.
- HTTP timeout handling.
- Cancellation handling.
- Connection failures.
- Response classification.
- Retry scheduling.
- Maximum attempt handling.
- Lease acquisition.
- Lease expiry and recovery.
- Concurrent worker protection.

### Security

- Invalid URL rejection.
- HTTPS enforcement.
- Loopback and private address rejection.
- Redirect handling.
- DNS resolution validation.
- Site boundary enforcement.

Tests must use controlled HTTP handlers and test database infrastructure. They must not depend on public external services.

## 13. Implementation milestones

### Phase 2.1 - Delivery model

- [x] Define endpoint entity.
- [x] Define subscription entity.
- [x] Define delivery entity.
- [x] Define delivery attempt entity.
- [x] Add database migration.
- [x] Add indexes and unique constraints.
- [x] Implement repositories.
- [x] Add persistence tests.

_Phase 2.1 complete (2026-12-04): migration `01000002_AddDeliveryModel`; build 0 warnings/errors; 47 automated tests pass._

### Phase 2.2 - Subscription matching

- [x] Implement endpoint management services.
- [x] Implement subscription management services.
- [x] Validate registered event types.
- [x] Implement event-to-subscription matching.
- [x] Create delivery records during event capture.
- [x] Ensure atomic persistence.
- [x] Add integration tests.

_Phase 2.2 complete (2026-12-04): endpoint and subscription services, registered-event validation, site-scoped matching, delivery snapshot creation, atomic event + delivery persistence; 75 automated tests pass._

### Phase 2.3 - Delivery engine

- [x] Confirm Oqtane background service conventions.
- [x] Implement background worker.
- [x] Implement safe delivery claiming.
- [x] Implement processing leases.
- [x] Implement HTTP request construction.
- [x] Implement controlled HTTP transport.
- [x] Implement response classification.
- [x] Add worker tests.

_Phase 2.3 complete (2026-12-22): background worker, atomic lease claiming, lease-aware completion, destination validation and HTTP transport; 151 automated tests pass._

### Phase 2.4 - Retry and recovery

- [x] Implement retry policy.
- [x] Implement exponential backoff and jitter.
- [x] Respect Retry-After.
- [x] Record delivery attempts.
- [x] Implement maximum attempt handling.
- [x] Implement lease recovery.
- [x] Add concurrency and recovery tests.

_Phase 2.4 complete (2026-12-22): response classification, bounded exponential backoff with deterministic jitter, Retry-After handling, attempt history, RetryScheduled claiming and maximum attempt handling; 193 automated tests pass._

### Phase 2.5 - Administration and verification

- [x] Implement basic endpoint UI.
- [x] Implement basic subscription UI.
- [x] Display basic delivery status.
- [x] Verify permissions and site isolation.
- [x] Complete security review of outbound destination handling.
- [x] Verify database migrations.
- [x] Run complete automated test suite.
- [x] Verify clean build (CI workflow updated; GitHub Actions run blocked by account billing lock).
- [x] Update architecture and roadmap.
- [x] Record Phase 2 verification results.

_Phase 2.5 complete (2026-12-22): endpoint, subscription and delivery administration UI; controllers and client services; security review hardening; 201 automated tests pass._

## 14. Definition of done

Phase 2 is complete when:

- An Oqtane module can publish an event using the existing abstraction.
- The Hub persists the event and its matching delivery records.
- Publishing does not wait for external HTTP delivery.
- The background engine delivers events to configured endpoints.
- Multiple subscriptions can receive the same event.
- Delivery attempts are recorded.
- Transient failures are retried.
- Permanent failures and exhausted retries are recorded.
- Interrupted processing can recover.
- Concurrent workers cannot normally claim the same delivery.
- Site isolation is maintained throughout.
- Baseline outbound destination security is implemented and tested.
- Basic endpoint and subscription configuration is available.
- Automated tests, build and CI pass.
- Documentation reflects the implemented behaviour.

## 15. Explicit exclusions

The following remain outside the initial Phase 2 scope:

- HMAC request signing.
- Secret rotation and advanced credential management.
- Inbound webhooks.
- Event transformation and mapping.
- Alternative delivery transports.
- Advanced filtering.
- Per-endpoint rate limiting.
- Dead-letter management UI.
- Event replay.
- Advanced monitoring and reporting.
- Exactly-once delivery guarantees.
- Native Oqtane event integration (`IEventSubscriber` bridge). This is a distinct integration workstream sequenced after Phase 2.5.

These may be considered in Phase 3 or Phase 5.

## 16. Phase 2 verification record

**Date:** 2026-12-22
**Environment:** Windows 11, .NET SDK 11.0.100, Oqtane 11.0.1, SQL Server LocalDB

| Check | Result |
|---|---|
| `dotnet build StudioElf.Module.WebhookHub.slnx` | Succeeded, 0 warnings, 0 errors |
| `dotnet test Tests/StudioElf.Module.WebhookHub.Tests.csproj` | 201 passed, 0 failed, 0 skipped |
| Database migrations | `01.00.00.00`, `01.00.00.01`, `01.00.00.02` applied; module version `1.0.0.2`; six module tables and all indexes/foreign keys present; no schema change required in 2.5 |
| Runtime smoke | Oqtane 11.0.1 started; root HTTP 200; `/api/WebhookEndpoint`, `/api/WebhookSubscription/events` and `/api/WebhookDelivery` mapped and returned 403 for anonymous requests; delivery worker claimed and processed a seeded delivery |
| Permissions and site isolation | Service tests cover View/Edit authorization, forced ambient site, cross-site reads and cross-site attempt queries returning empty; controllers enforce module View/Edit policies and entity authorization |
| Security review | HTTPS only, userinfo URLs rejected, private/loopback/link-local/CGNAT/multicast/reserved/documentation IPv4 and IPv6 rejected, DNS and connect-time IP validation, redirects and proxy disabled, timeouts bounded, lease exceeds maximum timeout, errors sanitised, destination URLs and payloads not logged |
| CI | Workflow pinned to Oqtane `v11.0.1`; local build and test steps verified; GitHub Actions runs blocked by account billing lock |

**Phase 2 status:** Implementation complete. CI run verification remains pending resolution of the GitHub account billing lock.

---

**StudioElf Webhook Hub**

*Reliable event delivery for the Oqtane ecosystem.*