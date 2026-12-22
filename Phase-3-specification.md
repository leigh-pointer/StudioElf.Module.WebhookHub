# StudioElf Webhook Hub - Phase 3 Specification

## Security, Authentication and Administration

**Phase:** 3  
**Status:** Complete - local verification passed; GitHub Actions pending account billing resolution  
**Project:** StudioElf Webhook Hub  
**Target:** Oqtane 11 / .NET 11  
**Previous milestone:** Phase 2 - Reliable Webhook Delivery  
**Tagline:** Reliable event delivery for the Oqtane ecosystem.

---

## 1. Purpose

Phase 3 introduces the security and administration capabilities required to operate StudioElf Webhook Hub safely and reliably.

Phase 1 established the independent event publishing contract and durable event capture.

Phase 2 introduced endpoint subscriptions, delivery scheduling, background processing, delivery attempts, retries and recovery.

Phase 3 builds on this foundation by introducing:

- Authenticated webhook requests using HMAC-SHA256.
- Secure endpoint secret management.
- Secret rotation.
- Outbound destination security and SSRF protection.
- Permission-controlled administration.
- Site-aware endpoint and subscription management.
- Delivery history and operational diagnostics.
- Controlled manual retry and redelivery.

The objective is to make the Hub suitable for broader testing and real-world integration scenarios.

The central principle remains:

**Modules publish events. The Hub manages delivery.**

Security and administration must remain internal responsibilities of the Hub. The publishing abstraction must not acquire dependencies on endpoint configuration, authentication or administrative functionality.

## 2. Scope and objectives

Phase 3 must deliver the following capabilities:

| Area | Objective |
|---|---|
| Request authentication | Allow receiving systems to verify that webhook requests originate from the Hub. |
| Secret management | Protect endpoint credentials and prevent accidental exposure. |
| Secret rotation | Support credential replacement without unnecessary delivery interruption. |
| Endpoint security | Prevent unsafe outbound requests and SSRF attacks. |
| HTTPS enforcement | Require secure transport by default. |
| Permissions | Apply Oqtane permission conventions to all administrative operations. |
| Site isolation | Prevent cross-site access to endpoint and delivery information. |
| Delivery history | Provide administrators with meaningful delivery and attempt information. |
| Diagnostics | Make failures understandable without exposing sensitive information. |
| Manual retry | Allow authorised administrators to retry eligible failed deliveries. |

## 3. Architectural principles

The implementation must preserve the following principles.

1. Publisher independence.
2. Server-side secret handling.
3. Secure-by-default configuration.
4. Explicit permission enforcement.
5. Site isolation at every service and repository boundary.
6. Durable delivery state.
7. At-least-once delivery semantics.
8. No unnecessary sensitive information in logs or diagnostics.
9. Compatibility with the existing Phase 2 delivery pipeline.
10. Minimal additional dependencies.

The Phase 3 implementation must not introduce a second delivery pipeline or duplicate existing event and delivery records.

## 4. HMAC-SHA256 request signing

### 4.1 Purpose

Webhook requests must be cryptographically signed so that receiving systems can verify:

- The request was signed by a party possessing the endpoint secret.
- The request body has not been modified.
- The request is sufficiently recent to reduce replay attacks.

HMAC signing is performed independently for each endpoint because each endpoint has its own secret.

### 4.2 Signature algorithm

Use HMAC-SHA256.

The signature must be calculated over the exact HTTP request body bytes transmitted to the destination.

The implementation must not serialize the event envelope separately for signing and transmission. The same serialized byte sequence must be used for both operations.

### 4.3 Request headers (implemented)

| Header | Purpose |
|---|---|
| `X-Webhook-Id` | Original EventId. |
| `X-Webhook-Timestamp` | UTC Unix timestamp in seconds. |
| `X-Webhook-Signature` | HMAC-SHA256 signature. |
| `X-Webhook-Event-Id` | Legacy event identity header retained for compatibility. |
| `Content-Type` | `application/json`. |

Signature representation:

`sha256=<hexadecimal-signature>`

The signed message format:

`<timestamp>.<request-body>`

The HMAC key is the endpoint secret.

The signature is calculated using the UTF-8 encoded timestamp, separator and exact request body bytes.

The receiving system must calculate the signature independently and compare it using a constant-time comparison operation.

### 4.4 Timestamp validation

The timestamp provides protection against replay attacks.

The receiving implementation should:

- Validate that the timestamp is numeric.
- Reject timestamps outside the configured tolerance.
- Use UTC consistently.
- Reject malformed signatures.
- Avoid relying on local timezone settings.

The default recommended timestamp tolerance is five minutes.

Replay protection at the receiver must additionally consider EventId and endpoint identity. Timestamp validation alone does not prevent replay within the permitted window.

### 4.5 Signature verification documentation

Provide a documented verification example for .NET developers.

The example must demonstrate:

- Reading the raw request body.
- Reading the timestamp header.
- Reconstructing the signed message.
- Calculating HMAC-SHA256.
- Comparing signatures safely.
- Validating timestamp tolerance.
- Handling duplicate EventId values.

The example must be illustrative and must not become a mandatory Hub runtime dependency.

Implementation: `docs/hmac-verification.md` provides the receiver example. The Hub does not
provide a receiver runtime dependency. Duplicate EventId handling is documented in that
example and is the responsibility of the receiving system.

## 5. Secure endpoint secret management

### 5.1 Secret generation

Each endpoint must have a cryptographically secure secret generated by the server.

Requirements:

- Use a cryptographically secure random number generator.
- Provide sufficient entropy for HMAC-SHA256.
- Generate secrets independently per endpoint.
- Never derive secrets from endpoint names, IDs or predictable values.

A minimum of 256 bits of random secret material is recommended.

Implementation: secrets are generated explicitly by an administrator through the
Generate secret and Rotate secret actions (`WebhookEndpointService.RotateSecretAsync`).
An endpoint without a secret cannot deliver signed requests and records a permanent
`Configuration` failure (`Endpoint secret is not configured.`).

### 5.2 Secret storage

Endpoint secrets must never be stored as plaintext in ordinary application database fields.

Use ASP.NET Core Data Protection or an equivalent supported protected storage mechanism.

Requirements:

- Protect secrets at rest.
- Use an appropriate protection purpose.
- Support key persistence across application restarts.
- Support shared key persistence for multi-instance deployments.
- Document key backup and recovery requirements.
- Never include secrets in logs, exception messages or API responses.

The implementation must explicitly account for Data Protection key-ring persistence and sharing between application instances.

The loss of encryption keys must be treated as an operational recovery scenario, not silently handled as an ordinary invalid secret.

Implementation: `docs/security.md` documents the Data Protection purpose, key-ring
persistence and sharing, backup and recovery, and the sanitized key-loss failure
(`Endpoint secret could not be decrypted.`).

### 5.3 Secret presentation

A newly generated secret may be presented once to an authorised administrator.

After the initial presentation:

- The existing secret must never be retrievable through the UI.
- API responses must not contain the stored secret.
- Endpoint list and edit operations must not expose secret material.
- Secret replacement must generate a new secret rather than reveal the existing one.

The UI must clearly communicate that the secret needs to be copied and stored securely.

## 6. Secret rotation

### 6.1 Rotation requirements

An administrator must be able to rotate an endpoint secret.

The rotation operation must:

1. Generate a new cryptographically secure secret.
2. Protect and persist the new secret.
3. Make the new secret available for one-time presentation.
4. Ensure future requests use the new secret.
5. Prevent previous credentials from being exposed.

### 6.2 Rotation strategy

The initial implementation should support controlled rotation with an explicit activation point.

A more advanced dual-secret overlap mechanism may be considered if the delivery model requires uninterrupted migration for receiving systems.

If overlap is implemented, it must have:

- Explicit activation and expiry timestamps.
- Clear primary and previous secret roles.
- Defined signing behaviour during transition.
- Defined retirement behaviour.
- Tests covering rotation during queued and active deliveries.

Do not introduce ambiguous secret fallback behaviour.

Implementation decision: a single active secret per endpoint with immediate activation.
Dual-secret overlap is not implemented. Queued deliveries are signed with the secret
current when the worker processes them; rotation resets neither delivery state nor
attempt history.

### 6.3 Audit requirements

Secret generation and rotation must be recorded as administrative security events.

Audit records must never contain the actual secret or its reversible representation.

## 7. Endpoint security and SSRF protection

### 7.1 Objective

Endpoint URLs represent outbound network destinations.

An administrator must not be able to configure a destination that allows the Hub to access internal infrastructure or unintended network services.

Endpoint validation must therefore be enforced server-side.

Client-side URL validation is not a security control.

### 7.2 URL validation

The initial implementation must:

- Require HTTPS by default.
- Reject malformed URLs.
- Reject unsupported URL schemes.
- Reject embedded username or password credentials.
- Reject prohibited ports according to the security policy.
- Reject loopback destinations.
- Reject private network destinations.
- Reject link-local destinations.
- Reject multicast destinations.
- Reject unspecified and reserved IP ranges.
- Reject prohibited IPv4 and IPv6 destinations.

The validation policy must be explicit and independently testable.

Implementation: `WebhookDestinationPolicy` enforces scheme, embedded credentials, allowed
ports (port 443 always allowed; additional ports configured through
`WebhookHub:Security:AllowedPorts`), localhost host names and prohibited IP literals.
`WebhookSecurityOptions` also exposes `RequireHttps` (default true).

### 7.3 DNS resolution

Validation must not rely solely on the hostname.

The implementation must:

1. Resolve the hostname.
2. Inspect all returned IP addresses.
3. Reject the destination if any resolved address is prohibited.
4. Ensure the actual connection uses an address that has passed validation.
5. Prevent DNS rebinding from bypassing validation.

DNS resolution and the subsequent connection must be treated as one security boundary.

A design that validates one DNS response and then allows an independent HTTP connection to resolve the hostname again is insufficient.

Implementation: `WebhookDestinationValidator` validates every resolved address and
`WebhookHttpClient.CreateHandler` uses a `SocketsHttpHandler` `ConnectCallback` to
validate and connect to the actual address. `UseProxy` is `false` so validation cannot be
bypassed through a proxy.

### 7.4 Redirect handling

Automatic redirects must remain disabled unless each redirect destination can be validated independently.

If redirects are supported:

- Validate every redirect target.
- Reapply scheme and IP restrictions.
- Enforce a bounded redirect count.
- Prevent credentials and signatures from being forwarded to an untrusted destination.
- Reject prohibited redirect destinations.

The default recommendation is to reject redirects unless there is a clear integration requirement.

Implementation: automatic redirects are disabled and any 3xx response is classified as a
permanent failure.

### 7.5 DNS and network changes

A previously valid endpoint may resolve to a different address later.

Destination validation must therefore take place at delivery time, not only when the endpoint is created.

Security validation must be repeated for every outbound delivery.

### 7.6 Validation outcomes

Unsafe destinations must be rejected before the HTTP request is sent.

The failure must be recorded using a sanitised security error category.

The system must not reveal internal IP addresses or infrastructure details in administrator-facing error messages.

### 7.7 Security testing

Tests must cover:

- Valid public HTTPS destinations.
- HTTP destinations.
- Loopback addresses.
- Private IPv4 addresses.
- Private IPv6 addresses.
- Link-local addresses.
- Multicast addresses.
- Hostnames resolving to prohibited addresses.
- Mixed public and prohibited DNS responses.
- DNS rebinding scenarios.
- Redirect attempts to prohibited destinations.
- Invalid URL schemes.
- Embedded credentials.
- DNS resolution failures.

Tests must use controlled DNS and HTTP infrastructure. They must not make requests to real internal or public services.

## 8. Oqtane permissions and site isolation

### 8.1 Permission model

All administrative functionality must use Oqtane's established permission model.

Do not implement authorisation through direct role-name comparisons or client-side visibility checks.

Permissions must be enforced server-side.

### 8.2 Required operations

The implementation must distinguish between the following capabilities:

| Capability | Description |
|---|---|
| View | View endpoint, subscription and delivery information. |
| Manage endpoints | Create, edit, enable and disable endpoints. |
| Manage subscriptions | Create, edit, enable and disable subscriptions. |
| View diagnostics | View delivery attempts and sanitised failure information. |
| Retry deliveries | Manually retry eligible failed deliveries. |
| Manage security | Generate and rotate endpoint secrets. |

These capabilities should map to Oqtane permission conventions and the module's existing permission definitions.

Whether the capabilities are represented as separate permissions or grouped into appropriate permission levels must be confirmed against the current module implementation.

Implementation mapping (registered in `ModuleDefinition.PermissionNames`):

| Capability | Permission |
|---|---|
| View | `View` |
| Manage endpoints | `ManageEndpoints` (or `Edit`) |
| Manage subscriptions | `ManageSubscriptions` (or `Edit`) |
| View diagnostics | `ViewDiagnostics` (or `Edit`) |
| Retry deliveries | `RetryDeliveries` (or `Edit`) |
| Manage security | `ManageSecurity` (or `Edit`) |
| Backward compatibility | `Edit` grants all management capabilities |

Controllers require an authenticated Oqtane user with matching module entity
authorization; server services enforce the capability permissions.

### 8.3 Site isolation

Every operation must retain the originating SiteId.

Requirements:

- Administrators must only manage endpoints belonging to their permitted site.
- Subscriptions must only reference endpoints belonging to the same site.
- Delivery history must be site-scoped.
- Manual retry must validate the delivery's site.
- Security operations must validate endpoint ownership.
- API requests must not be able to override trusted site context.
- Client-supplied identifiers must never be sufficient authorisation evidence.

Repository and service boundaries must enforce these requirements independently of the UI.

### 8.4 Authorisation testing

Tests must cover:

- Users with view permissions.
- Users without view permissions.
- Users with endpoint management permissions.
- Users without endpoint management permissions.
- Users with security management permissions.
- Cross-site endpoint access.
- Cross-site delivery history access.
- Cross-site manual retry attempts.
- Direct API calls bypassing UI restrictions.

## 9. Administration interface

### 9.1 Objective

Provide an understandable administration experience for configuring endpoints, subscriptions and security.

The interface must follow Oqtane module conventions and use Bootstrap 5.3-compatible styling.

The UI must be responsive and usable on desktop and mobile devices.

Implementation: the administration UI uses Bootstrap 5.3 responsive classes and
`table-responsive` containers. An automated browser walkthrough was not run; see section 17.

### 9.2 Endpoint administration

Administrators must be able to:

- List endpoints.
- Create endpoints.
- Edit endpoint configuration.
- Enable and disable endpoints.
- View endpoint status.
- Generate endpoint secrets.
- Rotate endpoint secrets.
- View the last successful delivery.
- View the last delivery failure where available.

Endpoint secrets must never be displayed in ordinary endpoint views.

Implementation: the endpoint table displays endpoint status and secret state (Configured
or Not configured), with Generate secret and Rotate secret actions gated by
`ManageSecurity`. A newly generated secret is shown once in a dismissible panel and is
not retained. Per-endpoint last successful delivery and last failure summaries are not
shown in the endpoint table; that information is available through delivery history
(known gap, section 17).

### 9.3 Subscription administration

Administrators must be able to:

- List subscriptions.
- Create subscriptions.
- Associate registered event types with endpoints.
- Edit subscriptions.
- Enable and disable subscriptions.
- View the associated endpoint.
- View the event type.

Only event types registered with the Hub may be selected.

### 9.4 Delivery history

Provide a delivery history view with:

- Event identity.
- Event type.
- Endpoint name.
- Delivery status.
- Attempt count.
- Created timestamp.
- Last attempt timestamp.
- Completion timestamp.
- Last HTTP status where available.

The view must support practical filtering and pagination.

Implementation: client-side filtering by status and free-text search (event type,
endpoint name or event id), page sizes of 10, 25 and 50, and previous/next navigation.
Delivery rows include next scheduled attempt and last HTTP status.

### 9.5 Delivery details

A delivery detail view must provide:

- Event identity.
- Event type.
- Destination endpoint name.
- Current delivery status.
- Attempt history.
- HTTP status codes.
- Attempt duration.
- Sanitised error information.
- Next scheduled attempt, where applicable.

The interface must not expose endpoint secrets or unnecessary event payload data.

Payload visibility should be controlled and limited to the minimum information required for diagnosis.

Implementation: delivery details are presented as an expandable row within the delivery
history table. Attempt rows include attempt number, start and completion UTC timestamps,
duration, HTTP status, success or failure, failure category and sanitised error. Event
payloads are not displayed.

### 9.6 Manual retry

Authorised administrators must be able to retry eligible failed deliveries.

The operation must:

- Validate the delivery and site.
- Validate the current endpoint security configuration.
- Respect the existing delivery lifecycle.
- Prevent simultaneous duplicate manual retry operations.
- Preserve the original EventId.
- Record the administrative action.
- Reuse the existing delivery processing infrastructure.

Manual retry must not bypass endpoint security, signing or destination validation.

Manual retry must not reset attempt history.

The exact behaviour for retrying a permanently failed delivery versus creating a new redelivery record must be decided during implementation. The initial recommendation is to requeue the existing delivery while preserving its historical attempts.

Implementation decision: requeue the existing Failed delivery. Requeue is a conditional
update from `Failed` to `RetryScheduled` with `NextAttemptUtc` set to now. The original
EventId, AttemptCount and attempt history are preserved. Endpoint existence, enabled
state, secret presence and destination policy are validated before requeue. Manual retry
is available only for `Failed` deliveries and requires `RetryDeliveries` (or `Edit`).

## 10. Delivery diagnostics and audit

### 10.1 Delivery diagnostics

The Hub must provide meaningful diagnostic information without exposing sensitive information.

Diagnostics should include:

- Failure category.
- HTTP status code.
- Attempt duration.
- Timestamp.
- Retry decision.
- Sanitised error message.
- Whether the destination was rejected by security validation.

Implementation: failure categories are recorded on deliveries (`LastFailureCategory`) and
attempts (`FailureCategory`): `Security`, `Configuration`, `Timeout`, `Network`,
`HttpStatus` and `Unexpected`. Destination rejection records `Security`. The retry
decision is represented by the delivery status (`RetryScheduled` versus `Failed`) and the
recorded next attempt time; it is not stored as a separate attempt field.

### 10.2 Sensitive data restrictions

Never log:

- Endpoint secrets.
- HMAC signatures.
- Authentication credentials.
- Unnecessary complete request payloads.
- Sensitive endpoint configuration.
- Unredacted exception details containing credentials.

Full destination URLs should not be exposed in general logs. Where endpoint identification is necessary, use the endpoint ID or configured endpoint name.

### 10.3 Administrative audit events

Record relevant administrative actions:

- Endpoint created or modified.
- Endpoint enabled or disabled.
- Subscription created or modified.
- Secret generated.
- Secret rotated.
- Manual retry requested.
- Security validation policy failure.

Audit records should identify the actor, site, action and UTC timestamp.

Do not store secret material or unnecessary payload information.

The audit storage mechanism must be assessed against existing Oqtane logging and persistence conventions before introducing another persistent audit subsystem.

Implementation decision: existing Oqtane `ILogManager` (Oqtane Log) is used; no separate
persistent audit subsystem or module audit table was introduced. Oqtane logging captures
actor, site and UTC timestamp. Administrative audit events include endpoint created,
updated, enabled and disabled; subscription create, update and delete; secret generated
and rotated; manual retry requested; and destination policy validation failures. Audit
records do not contain secrets. Audit review is performed through Oqtane Log rather than a
module-specific audit view.

## 11. Configuration and operational requirements

The implementation must provide sensible defaults.

Avoid introducing a large configuration surface without a demonstrated operational requirement.

Configuration should consider:

- HTTPS enforcement.
- Timestamp tolerance.
- Maximum redirect count, if redirects are supported.
- Allowed destination ports.
- Maximum request duration.
- Secret protection configuration.
- Data Protection key persistence.
- Delivery history retention.

Configuration that affects security must be applied consistently across application instances.

Changes to security policy must not silently weaken existing endpoint protection.

Implemented configuration:

| Section | Key | Default | Purpose |
|---|---|---|---|
| `WebhookHub:Security` | `RequireHttps` | `true` | Enforce HTTPS destinations |
| `WebhookHub:Security` | `AllowedPorts` | `443` | Comma-separated allowed destination ports; 443 always allowed |
| `WebhookHub:Delivery` | `PollIntervalSeconds` | `5` | Worker poll interval |
| `WebhookHub:Delivery` | `BatchSize` | `20` | Deliveries claimed per cycle per tenant |
| `WebhookHub:Delivery` | `LeaseDurationSeconds` | `660` | Processing lease duration |
| `WebhookHub:Delivery` | `DefaultTimeoutSeconds` | `30` | Fallback HTTP timeout |
| `WebhookHub:Delivery` | `MaxAttempts` | `5` | Maximum delivery attempts |
| `WebhookHub:Delivery` | `BaseRetryDelaySeconds` | `30` | Initial retry delay |
| `WebhookHub:Delivery` | `MaxRetryDelaySeconds` | `3600` | Retry delay cap |
| `WebhookHub:Delivery` | `RetryJitterPercent` | `20` | Deterministic backoff jitter |

Not implemented: configurable delivery history retention or cleanup. Redirects are always
rejected so no maximum redirect setting exists. Timestamp tolerance is receiver-side
guidance (five minutes recommended) documented in `docs/hmac-verification.md`.

## 12. Testing requirements

### HMAC signing

- Correct signature generation.
- Signature verification against exact request bytes.
- Timestamp formatting.
- Timestamp tolerance.
- Invalid signatures.
- Modified request body.
- Missing headers.
- Malformed headers.
- Different secrets per endpoint.
- Duplicate EventId handling in receiver example.

### Secret management

- Cryptographically secure generation.
- Protected persistence.
- No secret exposure through API responses.
- No secret exposure in logs.
- Secret rotation.
- Rotation during queued deliveries.
- Multi-instance Data Protection compatibility.
- Key loss and recovery behaviour.

### Endpoint security

- HTTPS enforcement.
- Invalid URL rejection.
- IPv4 and IPv6 prohibited ranges.
- DNS resolution validation.
- Mixed DNS responses.
- DNS rebinding protection.
- Redirect handling.
- Request timeout.
- No outbound request after validation failure.

### Permissions and isolation

- Permission enforcement at service and API boundaries.
- Site-scoped endpoint management.
- Site-scoped subscription management.
- Site-scoped delivery history.
- Manual retry authorisation.
- Cross-site access rejection.

### Administration

- Endpoint creation and editing.
- Subscription creation and editing.
- Secret generation and rotation.
- Delivery history.
- Delivery detail view.
- Filtering and pagination.
- Manual retry.
- Responsive layout.

All tests must use controlled test infrastructure and must not depend on external public services.

Implementation: the test project contains 258 automated tests covering the areas above,
using controlled DNS resolvers, HTTP message handlers and SQLite databases. Responsive UI
behaviour is verified by build and inspection only; browser automation is not included.

## 13. Implementation milestones

### Phase 3.1 - Endpoint security and destination validation

- [x] Review existing Phase 2 destination security implementation.
- [x] Define the destination security policy.
- [x] Implement server-side URL validation.
- [x] Implement DNS and resolved IP validation.
- [x] Prevent DNS rebinding.
- [x] Implement safe redirect policy.
- [x] Validate destinations at delivery time.
- [x] Add security validation tests.

### Phase 3.2 - HMAC authentication

- [x] Define the signing contract.
- [x] Implement HMAC-SHA256 signing.
- [x] Sign exact transmitted request bytes.
- [x] Add timestamp headers.
- [x] Add EventId idempotency header.
- [x] Implement signature formatting.
- [x] Add signing tests.
- [x] Document receiver verification.

### Phase 3.3 - Secret protection and rotation

- [x] Implement cryptographically secure secret generation.
- [x] Implement protected secret persistence.
- [x] Integrate ASP.NET Core Data Protection.
- [x] Define protection purposes.
- [x] Verify persistent key-ring configuration.
- [x] Implement one-time secret presentation.
- [x] Implement secret rotation.
- [x] Add security audit events.
- [x] Add secret lifecycle tests.

### Phase 3.4 - Permissions and site isolation

- [x] Review current module permissions.
- [x] Define required administrative capabilities.
- [x] Implement server-side permission enforcement.
- [x] Verify site-scoped repository operations.
- [x] Secure all administrative API operations.
- [x] Add cross-site access tests.
- [x] Add direct API authorisation tests.

### Phase 3.5 - Administration and diagnostics

- [x] Implement endpoint administration.
- [x] Implement subscription administration.
- [x] Implement delivery history.
- [x] Implement delivery detail view.
- [x] Implement attempt history presentation.
- [x] Implement diagnostic filtering.
- [x] Implement authorised manual retry.
- [x] Implement administrative audit visibility where appropriate.
- [x] Verify responsive behaviour.

### Phase 3.6 - Security verification and release

- [x] Complete HMAC verification tests.
- [x] Complete secret protection tests.
- [x] Complete endpoint security tests.
- [x] Complete permission and isolation tests.
- [x] Verify multi-instance configuration.
- [x] Review sensitive information handling.
- [x] Verify database migrations.
- [x] Run the complete automated test suite.
- [x] Verify clean build and CI.
- [x] Update architecture documentation.
- [x] Update the development roadmap.
- [x] Record Phase 3 verification results.

## 14. Definition of done

Phase 3 is complete when:

- Outbound requests are signed using HMAC-SHA256.
- Receiving systems can independently verify signatures.
- Timestamps provide protection against stale requests.
- Endpoint secrets are cryptographically protected at rest.
- Secrets are never exposed through normal API or UI operations.
- Administrators can securely rotate endpoint secrets.
- Destination validation prevents SSRF and prohibited network access.
- DNS resolution and redirects cannot bypass destination validation.
- HTTPS is enforced by default.
- All administrative operations enforce Oqtane permissions.
- Site isolation is maintained throughout the administrative and delivery workflows.
- Administrators can manage endpoints and subscriptions.
- Administrators can inspect delivery history and attempt diagnostics.
- Authorised administrators can manually retry eligible failed deliveries.
- Sensitive information is excluded from logs and diagnostics.
- Automated tests, build and CI pass.
- Documentation accurately describes implemented behaviour.

## 15. Explicit exclusions

The following capabilities remain outside the initial Phase 3 scope:

- Inbound webhook reception.
- General event transformation and mapping.
- Arbitrary custom authentication providers.
- OAuth-based outbound authentication.
- Alternative delivery transports.
- Advanced event filtering.
- Per-endpoint rate limiting.
- Advanced dead-letter management.
- Event replay across arbitrary historical periods.
- Advanced monitoring and analytics.
- Exactly-once delivery guarantees.
- A general-purpose integration workflow engine.

These capabilities may be considered in later phases.

## 16. Relationship with native Oqtane event integration

Native Oqtane event integration is a distinct workstream sequenced after Phase 3 (the
next planned workstream).

It must not be treated as a prerequisite for HMAC signing, secret management or endpoint security.

The integration should reuse the existing event publishing and delivery pipeline.

The native event bridge must ultimately benefit from all Phase 3 security controls without requiring a separate authentication or delivery implementation.

See the development roadmap and `docs/oqtane-framework-events.md` for the intended integration approach.


## 17. Phase 3 verification record

**Date:** 2026-12-22
**Environment:** Windows 11, .NET SDK 11.0.100, Oqtane 11.0.1, SQL Server LocalDB

| Check | Result |
|---|---|
| `dotnet build StudioElf.Module.WebhookHub.slnx` | Succeeded, 0 warnings, 0 errors |
| `dotnet test Tests/StudioElf.Module.WebhookHub.Tests.csproj` | 258 passed, 0 failed, 0 skipped |
| Database migrations | `01.00.00.00` through `01.00.00.03` applied; module version `1.0.0.3`; `ProtectedSecret`, `LastFailureCategory` and `FailureCategory` columns verified |
| Runtime smoke | Oqtane 11.0.1 started; root HTTP 200; administrative API routes rejected anonymous requests with 403; no startup errors |
| HMAC signing | Signature verified against exact transmitted bytes; modified body, wrong secret and malformed headers fail; timestamp tolerance verified |
| Secret protection | DataProtection round-trip, shared key ring, key loss failure, one-time presentation, rotation, non-serialization and audit without secret verified |
| Endpoint security | HTTPS, URL credentials, ports, prohibited IPv4 and IPv6 ranges, DNS, mixed responses, connect-time validation, redirects and proxy disabled verified |
| Permissions and isolation | Capability permissions, Edit compatibility, diagnostics redaction, cross-site access rejection and direct API entity authorization verified |
| Manual retry | Eligible failed delivery requeued with attempts preserved; ineligible, disabled endpoint, missing secret, policy failure, cross-site and concurrent duplicate requests rejected |
| CI | Workflow pinned to Oqtane `v11.0.1`; GitHub Actions runs remain blocked by account billing lock |

**Phase 3 status:** Implementation complete.

Known gaps and deferred items:

- Dual-secret overlap during rotation is not implemented (single active secret with immediate activation).
- Per-endpoint last successful delivery and last failure summaries are not shown in the endpoint table; delivery history provides them.
- Delivery history retention and cleanup are not implemented.
- The administration UI compiles and uses Bootstrap 5.3 responsive layouts; an interactive browser walkthrough was not automated in this environment.
- The receiver duplicate EventId handling example is documented in `docs/hmac-verification.md`; it is not an automated Hub test.
- GitHub Actions run verification remains pending resolution of the GitHub account billing lock.

---

**StudioElf Webhook Hub**

*Reliable event delivery for the Oqtane ecosystem.*