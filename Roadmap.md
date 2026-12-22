# StudioElf Webhook Hub - Development Roadmap

## Overview

This roadmap describes the planned development of StudioElf Webhook Hub.

The project is being developed incrementally, establishing a reusable event publishing foundation before introducing persistent delivery, endpoint management, security and advanced integration capabilities.

The roadmap represents planned functionality, not a declaration that all listed capabilities are currently implemented.

**Current project status:** Phase 2 complete (2026-12-22). Delivery model, subscription matching, atomic delivery creation, background delivery engine, retry and recovery, and basic administration are implemented. Next: native Oqtane event integration, then Phase 3 security and administration.

## Phase 1: Foundation

**Objective:** Establish the project architecture and demonstrate independent event publishing and initial event capture.

### Planned deliverables

- Establish the GitHub repository and project documentation.
- Define the independent event publishing abstraction.
- Define a standard event envelope.
- Introduce event registration.
- Implement initial event capture.
- Associate events with their originating Oqtane site.
- Persist captured events.
- Provide an example Oqtane module demonstrating event publishing.
- Add automated tests for the publishing and capture mechanisms.

### Acceptance criteria

- The solution builds successfully.
- The publishing abstraction is independent of the Hub implementation.
- An example module can publish an event without referencing Hub internals.
- The Hub can receive and persist a published event.
- Event identity, type, timestamp and site context are retained.
- Core behaviour is covered by automated tests.
- Developer documentation explains how publishing works.

**Outcome:** A working foundation demonstrating the architectural separation between event publishers and the Hub.

## Phase 2: Reliable webhook delivery

**Objective:** Introduce durable asynchronous delivery to external systems.

### Planned deliverables

- Implement a persistent event outbox.
- Introduce endpoint configuration.
- Introduce event subscriptions.
- Match published events against subscriptions.
- Implement an asynchronous delivery engine.
- Add configurable delivery timeouts.
- Introduce delivery status tracking.
- Implement retry policies.
- Add exponential backoff.
- Support recovery of interrupted processing.

### Acceptance criteria

- Events can be associated with one or more subscriptions.
- Delivery takes place outside the original publishing request.
- Pending delivery work survives application restarts.
- Failed deliveries can be retried.
- Delivery attempts are recorded.
- Duplicate deliveries can be identified through event identity.
- Site isolation is maintained throughout processing.

**Outcome:** A functioning webhook delivery infrastructure.

## Native Oqtane event integration (after Phase 2)

**Objective:** Let an administrator subscribe to native Oqtane entity events without requiring every module developer to write publishing code.

This is a distinct integration workstream, sequenced after Phase 2.5. It reuses the Phase 2 delivery pipeline; it is not part of the delivery engine itself.

### Planned deliverables

- An `IEventSubscriber` bridge in the Hub server assembly.
- Capture of `Create`, `Update`, `Delete`, `Login`, `Logout` and `Download` actions.
- Ignore `Refresh` and `Reload` actions.
- A reference-only `oqtane.entity.changed` event with tenant, site, entity, action and occurrence time.
- Subscription configuration for native events alongside module-published events.
- Install-and-configure validation for a fresh Webhook Hub installation.

### Acceptance criteria

- An administrator can subscribe to native Oqtane events after installing Webhook Hub, without writing code.
- Native events flow through the same outbox, delivery, retry and attempt history as module-published events.
- Refresh/Reload noise is excluded.
- The native event bridge does not block or degrade the originating Oqtane operation.

**Outcome:** Webhook Hub is useful immediately after installation, while retaining the module publishing contract for custom business events.

## Phase 3: Security and administration

**Objective:** Provide secure endpoint management and operational administration.

### Planned deliverables

- HMAC-SHA256 request signing.
- Timestamp-based signature validation.
- Protected endpoint secrets.
- Secret rotation.
- HTTPS enforcement by default.
- Endpoint validation.
- SSRF protection.
- Redirect and DNS rebinding protection.
- Oqtane permission-based administration.
- Site-aware endpoint and subscription management.
- Delivery history and diagnostics.
- Manual retry functionality.

### Acceptance criteria

- Requests can be authenticated by receiving systems.
- Secrets are not exposed to client-side code or logs.
- Unsafe endpoint destinations are rejected.
- Administrators can manage endpoints and subscriptions within their permitted site.
- Delivery failures can be diagnosed.
- Operational actions are appropriately permission-controlled.

**Outcome:** A secure and manageable webhook infrastructure suitable for broader testing.

## Phase 4: Developer experience

**Objective:** Make event publishing accessible to third-party Oqtane module developers.

### Planned deliverables

- Package the reusable publishing abstractions.
- Provide developer integration documentation.
- Provide module publishing examples.
- Establish event naming conventions.
- Document payload versioning.
- Provide event discovery capabilities.
- Introduce testing utilities.
- Provide endpoint testing and diagnostics.

### Acceptance criteria

- Developers can integrate event publishing without referencing Hub internals.
- Documentation explains the publishing contract and expected payload structure.
- Example modules demonstrate the intended integration approach.
- Compatibility and versioning expectations are documented.

**Outcome:** A reusable developer-facing event publishing capability for the Oqtane ecosystem.

## Phase 5: Advanced capabilities

**Objective:** Extend the Hub to support more complex integration scenarios.

### Potential deliverables

- Advanced event filtering.
- Event transformation and mapping.
- Per-endpoint rate limiting.
- Delivery concurrency controls.
- Dead-letter event management.
- Event replay and redelivery.
- Inbound webhook reception.
- External event ingestion.
- Integration templates.
- Additional delivery transports.
- Advanced monitoring and operational reporting.

### Acceptance criteria

Each capability will have its own requirements, security review and acceptance criteria before implementation.

**Outcome:** An extensible integration platform capable of supporting more advanced Oqtane integration scenarios.

## Development principles

The project will follow these principles throughout all phases:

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

The project will not attempt to implement every planned capability before publishing an initial usable version.

Each phase should establish a working foundation for the next.

Features may be refined, reprioritised or deferred as implementation experience and community feedback provide better insight into actual requirements.

## Current milestone

**Phase 2: Reliable webhook delivery - complete**

Endpoints, subscriptions, durable delivery records, background HTTP delivery, retry and
recovery, attempt history and basic administration are implemented. The next workstream
is native Oqtane event integration, followed by Phase 3 security and administration.

---

**StudioElf Webhook Hub**  
*Reliable event delivery for the Oqtane ecosystem.*