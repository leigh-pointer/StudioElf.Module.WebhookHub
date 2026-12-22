# StudioElf Webhook Hub - Phase 3 Specification

## Security, Authentication and Administration

**Phase:** 3  
**Status:** Proposed  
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

### 4.3 Proposed request headers

| Header | Purpose |
|---|---|
| `X-Webhook-Id` | Original EventId. |
| `X-Webhook-Timestamp` | UTC Unix timestamp in seconds. |
| `X-Webhook-Signature` | HMAC-SHA256 signature. |
| `Content-Type` | `application/json`. |

Proposed signature representation:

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

## 5. Secure endpoint secret management

### 5.1 Secret generation

Each endpoint must have a cryptographically secure secret generated by the server.

Requirements:

- Use a cryptographically secure random number generator.
- Provide sufficient entropy for HMAC-SHA256.
- Generate secrets independently per endpoint.
- Never derive secrets from endpoint names, IDs or predictable values.

A minimum of 256 bits of random secret material is recommended.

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

### 7.4 Redirect handling

Automatic redirects must remain disabled unless each redirect destination can be validated independently.

If redirects are supported:

- Validate every redirect target.
- Reapply scheme and IP restrictions.
- Enforce a bounded redirect count.
- Prevent credentials and signatures from being forwarded to an untrusted destination.
- Reject prohibited redirect destinations.

The default recommendation is to reject redirects unless there is a clear integration requirement.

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

## 13. Implementation milestones

### Phase 3.1 - Endpoint security and destination validation

- [ ] Review existing Phase 2 destination security implementation.
- [ ] Define the destination security policy.
- [ ] Implement server-side URL validation.
- [ ] Implement DNS and resolved IP validation.
- [ ] Prevent DNS rebinding.
- [ ] Implement safe redirect policy.
- [ ] Validate destinations at delivery time.
- [ ] Add security validation tests.

### Phase 3.2 - HMAC authentication

- [ ] Define the signing contract.
- [ ] Implement HMAC-SHA256 signing.
- [ ] Sign exact transmitted request bytes.
- [ ] Add timestamp headers.
- [ ] Add EventId idempotency header.
- [ ] Implement signature formatting.
- [ ] Add signing tests.
- [ ] Document receiver verification.

### Phase 3.3 - Secret protection and rotation

- [ ] Implement cryptographically secure secret generation.
- [ ] Implement protected secret persistence.
- [ ] Integrate ASP.NET Core Data Protection.
- [ ] Define protection purposes.
- [ ] Verify persistent key-ring configuration.
- [ ] Implement one-time secret presentation.
- [ ] Implement secret rotation.
- [ ] Add security audit events.
- [ ] Add secret lifecycle tests.

### Phase 3.4 - Permissions and site isolation

- [ ] Review current module permissions.
- [ ] Define required administrative capabilities.
- [ ] Implement server-side permission enforcement.
- [ ] Verify site-scoped repository operations.
- [ ] Secure all administrative API operations.
- [ ] Add cross-site access tests.
- [ ] Add direct API authorisation tests.

### Phase 3.5 - Administration and diagnostics

- [ ] Implement endpoint administration.
- [ ] Implement subscription administration.
- [ ] Implement delivery history.
- [ ] Implement delivery detail view.
- [ ] Implement attempt history presentation.
- [ ] Implement diagnostic filtering.
- [ ] Implement authorised manual retry.
- [ ] Implement administrative audit visibility where appropriate.
- [ ] Verify responsive behaviour.

### Phase 3.6 - Security verification and release

- [ ] Complete HMAC verification tests.
- [ ] Complete secret protection tests.
- [ ] Complete endpoint security tests.
- [ ] Complete permission and isolation tests.
- [ ] Verify multi-instance configuration.
- [ ] Review sensitive information handling.
- [ ] Verify database migrations.
- [ ] Run the complete automated test suite.
- [ ] Verify clean build and CI.
- [ ] Update architecture documentation.
- [ ] Update the development roadmap.
- [ ] Record Phase 3 verification results.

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

Native Oqtane event integration remains a distinct workstream following Phase 2.

It must not be treated as a prerequisite for HMAC signing, secret management or endpoint security.

The integration should reuse the existing event publishing and delivery pipeline.

The native event bridge must ultimately benefit from all Phase 3 security controls without requiring a separate authentication or delivery implementation.

See the development roadmap and `docs/oqtane-framework-events.md` for the intended integration approach.

---

**StudioElf Webhook Hub**

*Reliable event delivery for the Oqtane ecosystem.*