# StudioElf Webhook Hub
## Phase 4 Specification: Developer Experience

**Status:** Complete - local verification passed; GitHub Actions pending account billing resolution  
**Target platform:** Oqtane 11.0.1 / .NET 11  
**Project:** StudioElf.Module.WebhookHub  
**Phase:** 4  
**Prerequisites:** Phases 1, 2 and 3 complete

---

## 1. Purpose

Phase 4 transforms the existing event publishing infrastructure into a developer-facing capability that can be adopted by independently developed Oqtane modules.

Phases 1 to 3 established the publishing contract, event registry, event envelope, durable delivery infrastructure, security controls and administration capabilities.

Phase 4 focuses on making those capabilities straightforward to consume, understand, test and extend.

The intended outcome is that a third-party Oqtane developer can integrate event publishing into an existing module without needing to reference or understand the internal implementation of Webhook Hub.

**The central objective is developer adoption.**

A developer should be able to:

1. Discover the Webhook Hub publishing capability.
2. Install the publishing abstractions package.
3. Define and register an event.
4. Inject and use `IWebhookEventPublisher`.
5. Understand the event envelope and payload versioning rules.
6. Test event publishing independently.
7. Install Webhook Hub and configure subscriptions.
8. Verify that events are being delivered.

Phase 4 should establish the documentation, examples, packages and tooling needed to support external contributors and early adopters.

## 2. Scope and objectives

Phase 4 will deliver six principal capabilities:

1. Reusable developer package distribution.
2. Formal event naming and payload versioning conventions.
3. Event discovery and registration guidance.
4. Additional integration examples.
5. Publisher testing utilities.
6. Endpoint testing and developer diagnostics.

The implementation must preserve the architectural separation established in Phase 1.

A publishing module must not require references to:

- Hub repositories.
- Hub database entities.
- Hub persistence implementations.
- Delivery worker services.
- Endpoint management services.
- HMAC signing implementation.
- Secret management implementation.
- Internal Hub administration services.

The publishing abstraction remains the public integration boundary.

## 3. Architectural principles

### 3.1 Independent publishing

Third-party modules reference only the public publishing abstractions package.

The Hub implementation remains responsible for capture, persistence, subscription matching and delivery.

### 3.2 Minimal dependencies

The abstractions package must remain lightweight.

It must not introduce dependencies on:

- Oqtane assemblies.
- Entity Framework Core.
- ASP.NET Core hosting.
- HTTP clients.
- Database providers.
- Hub implementation projects.

Additional dependencies must be justified and documented.

### 3.3 Explicit event registration

Event registration remains explicit through `WebhookEventRegistration`.

Phase 4 does not introduce unrestricted assembly scanning or implicit event registration.

Duplicate registrations must continue to fail deterministically.

### 3.4 Backwards compatibility

Existing publishing modules must continue to work when the abstractions package is upgraded within its documented compatibility range.

Changes to public contracts must be deliberate, versioned and documented.

### 3.5 Developer-first documentation

Documentation must explain not only which API to call, but also why the publishing model exists, what guarantees it provides and what it does not guarantee.

### 3.6 No hidden runtime dependency

Installing the abstractions package does not install the Webhook Hub runtime.

The documentation and package metadata must clearly explain that an `IWebhookEventPublisher` implementation must be registered by an installed Hub instance.

---

## 4. Phase 4.1: Package distribution

### Objective

Make the public publishing abstractions available as a reusable package.

### Requirements

Package the existing `StudioElf.WebhookHub.Abstractions` project for distribution through NuGet.

The package must contain the public contracts required by independently developed Oqtane modules:

- `IWebhookEventPublisher`
- `WebhookEventPublishContext`
- `WebhookEventRegistration`

The package must not contain Hub implementation code.

### Package metadata

The package must include:

- Package ID.
- Semantic version.
- Project description.
- StudioElf ownership and repository URL.
- MIT licence information.
- Release notes.
- Supported framework information.
- Package tags for Oqtane, .NET and webhooks.

### Versioning

Use semantic versioning.

- Patch: compatible corrections and documentation updates.
- Minor: backwards-compatible public additions.
- Major: breaking public contract changes.

The package version must be independent of the Oqtane module's internal database migration version.

### Build and release

Provide a repeatable package build and validation process.

The process must:

- Build the abstractions project independently.
- Produce a valid NuGet package.
- Validate package contents.
- Verify that no Hub implementation dependencies are included.
- Support local package testing before publication.
- Support automated release publication when credentials and release infrastructure are configured.

Package publication must not require publishing the complete Webhook Hub module.

### Acceptance criteria

- The abstractions package builds independently.
- The package can be installed by another Oqtane module.
- A consuming project can compile against the public contracts.
- The package does not introduce a dependency on Hub internals.
- Package version and release notes are traceable to source control.

---

## 5. Phase 4.2: Event naming and payload versioning

### Objective

Establish consistent conventions for events published by independently developed modules.

### Event naming

Event names are stable identifiers.

Recommended format:

`{domain}.{entity}.{action}`

Examples:

- `crm.contact.created`
- `crm.contact.updated`
- `crm.company.created`
- `helpdesk.ticket.created`
- `helpdesk.ticket.closed`
- `orders.order.submitted`

Event names must:

- Be lowercase.
- Use dot-separated segments.
- Be descriptive and unambiguous.
- Remain stable after publication.
- Avoid implementation-specific CLR type names.
- Avoid embedding tenant, site or customer identifiers.

Event naming must be documented as a convention rather than enforced as a restriction on all future use cases.

### Payload versioning

Every registered event declares a schema version.

The existing `WebhookEventRegistration` descriptor remains the authoritative source of the event type and schema version.

Rules:

1. New event types begin at schema version 1.
2. Compatible payload additions may use an existing version only when the documented compatibility policy permits them.
3. Changes that alter the meaning or interpretation of existing fields require a new schema version.
4. Existing versions must not silently change meaning.
5. Consumers must be able to identify the event type and schema version from the event envelope.
6. Breaking payload changes must be documented.

### Payload design

Payloads should contain business-relevant event data rather than entire database entities.

Developers should:

- Prefer stable identifiers.
- Include only information consumers need.
- Avoid serialising navigation properties or ORM entities.
- Avoid credentials, secrets and unnecessary personal data.
- Use explicit UTC timestamps where required.
- Document nullable and optional properties.
- Consider GDPR and data minimisation requirements.

### Acceptance criteria

- Event naming conventions are documented.
- Payload versioning rules are documented with examples.
- Existing event registrations remain compatible.
- Example payloads demonstrate appropriate business-event design.
- Developers can determine how to evolve an event without breaking consumers.

---

## 6. Phase 4.3: Event discovery and registration

### Objective

Make available event types understandable and discoverable to developers and administrators.

### Existing capability

The current implementation uses explicit `WebhookEventRegistration` descriptors.

The Hub builds its event registry from registered descriptors. Registered event types are exposed through subscription administration.

Phase 4 must build on this implementation rather than introduce a competing registration mechanism.

### Developer discovery

Provide documentation explaining:

- Where event registrations are declared.
- How registration works during Oqtane module startup.
- How the Hub consumes registrations.
- How duplicate registrations are handled.
- How event names and schema versions are represented.
- How developers can verify that their event type is available.

### Administrative discovery

Review the existing event type selection in subscription administration.

Confirm that the interface clearly presents:

- Event type.
- Schema version.
- Publisher context where available.
- Useful descriptions where metadata is available.

Do not introduce a second event catalogue unless the existing registry cannot satisfy the requirement.

### Optional registration metadata

Consider whether the public registration descriptor should support optional descriptive metadata, such as:

- Display name.
- Description.
- Publisher module identifier.

Any extension must preserve the existing constructor and registration behaviour where practical.

Metadata must not become an authorization mechanism.

### Runtime discovery limitations

Registration is process-local configuration.

Phase 4 must document that registrations are discovered through application startup and are not dynamically synchronized across application instances.

### Acceptance criteria

- Developers can register event types using the documented approach.
- Administrators can identify registered event types.
- Schema versions are visible where relevant.
- Registration errors are understandable.
- No implicit or unrestricted assembly scanning is introduced.

---

## 7. Phase 4.4: Developer examples and integration templates

### Objective

Provide practical examples that demonstrate how independent Oqtane modules integrate with Webhook Hub.

The existing example is an illustrative library rather than an installable Oqtane module. Phase 4 should retain that lightweight example and introduce additional practical integration examples.

### Required examples

**Example A: Minimal publisher**

Demonstrate:

- Event definition.
- Event registration.
- Dependency injection.
- Publishing through `IWebhookEventPublisher`.
- Cancellation token propagation.

**Example B: Business module integration**

Demonstrate a realistic Oqtane module publishing events after successful business operations.

The example should show:

- A service performing a business operation.
- Publishing an event after the operation succeeds.
- A business-specific payload.
- Appropriate error handling.
- No dependency on Hub persistence or delivery implementation.

The example must explicitly explain the absence of a transactional outbox guarantee between the business operation and Hub capture.

**Example C: Multiple event types**

Demonstrate a module registering and publishing more than one event type.

**Example D: Consumer integration**

Provide an example of a receiving application verifying the HMAC signature and handling EventId idempotency.

This may build on the existing `docs/hmac-verification.md` documentation.

### Integration template

Provide a reusable starting point or documented template for a third-party Oqtane module.

The template should demonstrate the intended project structure and integration conventions without copying the complete Hub implementation.

### Acceptance criteria

- Examples compile against the published abstractions package.
- Examples do not reference Hub implementation projects.
- Developers can follow the examples without needing undocumented knowledge.
- The business integration example accurately explains publishing and persistence guarantees.
- Examples include appropriate cancellation and error handling.

---

## 8. Phase 4.5: Publisher testing utilities

### Objective

Make it straightforward for developers to test modules that publish events.

### Testing requirements

Developers must be able to test their event-producing services without requiring a running Webhook Hub installation.

The testing approach should support:

- Verifying that the expected event was published.
- Verifying the event payload.
- Verifying the supplied cancellation token.
- Verifying publishing order where relevant.
- Verifying that publishing is not performed when the business operation fails.
- Simulating publishing failures.
- Testing event registration descriptors.

### Proposed testing utility

Evaluate a small `StudioElf.WebhookHub.Testing` package.

It may provide a test implementation of `IWebhookEventPublisher` that records published events and exposes them to assertions.

Possible capabilities:

- Recorded event collection.
- Generic event retrieval.
- Event type verification.
- Payload inspection.
- Configurable publishing failures.
- Cancellation verification.

The test implementation must not pretend to provide real persistence or delivery.

### Design constraints

- Keep the production abstractions package free of testing dependencies.
- Avoid introducing a large mocking framework dependency.
- Do not require an Oqtane runtime.
- Keep the testing package optional.
- Ensure test utilities do not create a second production publishing contract.

### Acceptance criteria

- A developer can test a publisher without installing the Hub.
- Tests can inspect published event payloads.
- Tests can simulate failures and cancellation.
- The testing utility package remains independent of Hub internals.
- Documentation includes a complete example test.

---

## 9. Phase 4.6: Endpoint testing and developer diagnostics

### Objective

Provide developers and administrators with a practical way to verify endpoint configuration and integration readiness.

Phase 3 already provides delivery history, attempt diagnostics, failure categories and manual retry.

Phase 4 should extend this foundation with controlled endpoint testing.

### Endpoint testing

Evaluate an explicit endpoint test operation.

The operation should:

- Be initiated by an authorised administrator.
- Use the configured endpoint.
- Apply the same destination security policy as normal delivery.
- Apply the configured request timeout.
- Use the configured HMAC signing implementation.
- Avoid exposing endpoint secrets.
- Return a sanitised success or failure result.
- Record an appropriate audit event.

### Test request

The test request should use a documented diagnostic payload with a clear indication that it is a test.

It must not be represented as a real business event.

The operation must not create misleading business delivery records or alter the status of existing deliveries.

The receiving system should be able to distinguish a test request from an ordinary business event.

### Diagnostics

Provide useful feedback for:

- Destination validation failures.
- DNS resolution failures.
- Connection failures.
- Timeout failures.
- HTTP response failures.
- HMAC configuration problems.
- Successful endpoint communication.

Diagnostics must remain sanitised.

Never display:

- Endpoint secrets.
- HMAC signatures.
- Protected secret material.
- Sensitive authentication data.
- Unredacted exception details.

### Security

The test operation must not bypass Phase 3 controls.

It must use the existing endpoint security and transport implementation rather than creating a separate HTTP client path with weaker validation.

Redirects remain disabled. Proxy behaviour remains consistent with the established security policy.

### Acceptance criteria

- An authorised administrator can test an endpoint.
- The request uses the configured security and signing implementation.
- The receiving system can identify a test request.
- Results are sanitised and understandable.
- Test requests do not create misleading business delivery history.
- The operation is permission-controlled and audited.

---

## 10. Documentation deliverables

Phase 4 must produce a coherent developer documentation set.

Recommended documentation structure:

| Document | Purpose |
|---|---|
| `docs/developer-getting-started.md` | First successful integration |
| `docs/event-publishing.md` | Publishing contract and runtime behaviour |
| `docs/event-naming.md` | Event naming and schema versioning |
| `docs/payload-design.md` | Payload design and data minimisation |
| `docs/developer-testing.md` | Testing publisher integrations |
| `docs/integration-examples.md` | Practical Oqtane integration examples |
| `docs/package-reference.md` | Package installation and compatibility |
| `docs/hmac-verification.md` | Receiver-side verification |
| `docs/security.md` | Existing security and operational guidance |

Documentation must use working code examples that match the actual public API.

The getting-started guide should allow a developer unfamiliar with the project to complete a basic integration without needing to read the entire architecture document.

---

## 11. Testing and quality requirements

Phase 4 must maintain the quality established in earlier phases.

### Package tests

- Independent abstractions build.
- Package contents validated.
- Package dependency graph checked.
- Package installation tested from a local feed.
- Compatibility verified against supported target frameworks.

### Contract tests

- Existing publishing overloads remain available.
- Cancellation behaviour remains correct.
- Registration behaviour remains deterministic.
- Event names and schema versions remain correctly represented.
- Public API compatibility is reviewed.

### Example tests

- Examples compile against the distributed package.
- Example registrations are valid.
- Publishing examples use only public abstractions.
- Consumer verification examples match the implemented signing contract.

### Testing utilities

- Recorded event inspection.
- Cancellation behaviour.
- Simulated failures.
- Multiple event types.
- No dependency on a running Oqtane instance.

### Endpoint diagnostics

- Successful test request.
- Invalid destination rejection.
- Timeout handling.
- HTTP failure handling.
- HMAC verification.
- Permission enforcement.
- Site isolation.
- Audit behaviour.
- Sensitive information redaction.

All tests must use controlled infrastructure and must not depend on external public services.

The complete solution build and test suite must remain green.

---

## 12. Implementation milestones

### Phase 4.1 - Package distribution

- [x] Review the existing abstractions project and public API.
- [x] Define package identity and versioning.
- [x] Configure NuGet package metadata.
- [x] Produce the package independently.
- [x] Validate package contents and dependencies.
- [x] Test installation through a local package feed.
- [x] Document package consumption.

### Phase 4.2 - Event conventions and versioning

- [x] Define event naming conventions.
- [x] Define payload schema versioning policy.
- [x] Document payload design.
- [x] Document compatibility expectations.
- [x] Provide representative examples.
- [x] Review existing registration behaviour.

### Phase 4.3 - Event discovery and registration

- [x] Document explicit event registration.
- [x] Review event type presentation in administration.
- [x] Make schema version information discoverable.
- [x] Evaluate optional descriptive registration metadata.
- [x] Document startup and multi-instance discovery limitations.
- [x] Add tests for any public registration extensions.

### Phase 4.4 - Examples and integration templates

- [x] Improve the minimal publisher example.
- [x] Add a realistic business module integration example.
- [x] Add multiple event type example.
- [x] Add receiver verification example.
- [x] Provide a reusable integration template.
- [x] Verify all examples against the published package.

### Phase 4.5 - Publisher testing utilities

- [x] Evaluate the separate Testing package.
- [x] Define the test publisher API.
- [x] Implement recorded event inspection.
- [x] Support simulated failures and cancellation.
- [x] Add package tests.
- [x] Document publisher testing.

### Phase 4.6 - Endpoint testing and diagnostics

- [x] Review existing endpoint and delivery services.
- [x] Define a safe endpoint test operation.
- [x] Reuse existing transport and destination validation.
- [x] Reuse existing HMAC signing.
- [x] Implement test request identification.
- [x] Implement sanitised diagnostic results.
- [x] Add permission and audit enforcement.
- [x] Add automated tests.

### Phase 4.7 - Documentation, validation and release

- [x] Complete developer documentation.
- [x] Verify all code examples.
- [x] Verify package installation and consumption.
- [x] Run the complete build.
- [x] Run the complete automated test suite.
- [x] Review public API compatibility.
- [x] Review security implications.
- [x] Update README.
- [x] Update Architecture.md.
- [x] Update Roadmap.md.
- [x] Record verification results.
- [x] Prepare Phase 4 release.

---

## 13. Definition of done

Phase 4 is complete when:

1. The publishing abstractions are distributed as a reusable package.
2. A third-party Oqtane module can consume the package independently.
3. Event naming and payload versioning conventions are documented.
4. Event registration and discovery are clearly explained.
5. Practical integration examples are available and verified.
6. Developers can test publishers without installing Webhook Hub.
7. Endpoint testing and diagnostics are available through the existing security architecture.
8. Public APIs and package compatibility are documented.
9. Documentation accurately describes implemented behaviour and limitations.
10. The full solution builds successfully.
11. All automated tests pass.
12. The repository documentation reflects the actual implementation.

---

## 14. Explicit exclusions

The following capabilities are not part of Phase 4:

- Native Oqtane framework event integration.
- Inbound webhook reception.
- General event transformation and mapping.
- Advanced event filtering.
- Per-endpoint rate limiting.
- Advanced dead-letter management.
- Historical event replay.
- Additional delivery transports.
- Exactly-once delivery guarantees.
- A general-purpose integration workflow engine.
- Automatic cross-instance event registration discovery.

These remain separate workstreams or candidates for Phase 5.

---

## 15. Relationship with native Oqtane event integration

Native Oqtane event integration remains a separate workstream identified in the roadmap.

It should reuse the established publishing and delivery infrastructure.

It is not a prerequisite for the developer package, event conventions, examples or publisher testing utilities.

The workstream may be delivered before, during or after Phase 4 according to implementation priorities, but its status must be tracked separately.

It must not be silently included in Phase 4 acceptance criteria.

**Delivery note:** The native Oqtane event integration was delivered after Phase 4 as Example E in `Examples/OqtaneEvents`, documented in `docs/oqtane-events-example.md`, with its own verification record in `Examples/OqtaneEvents/Make Oqtane Events Actionable.md` section 16. Phase 4 acceptance criteria above remain unchanged.

---

## 16. Contributor readiness

Phase 4 is intended to establish the technical foundation for inviting external developers to participate.

Before actively seeking contributors, the repository should provide:

- A clear project overview.
- A working getting-started guide.
- A published or locally consumable abstractions package.
- Verified examples.
- Documented architecture and design decisions.
- Clear issue reporting and contribution instructions.
- A defined process for proposing changes.
- Build and test instructions.
- A clear distinction between supported functionality and planned capabilities.

A contributor should be able to clone the repository, understand the architecture, build the solution, run the tests and identify a useful contribution without requiring private guidance from the original author.

Contribution guidelines should establish expectations for:

- Issue discussion before substantial changes.
- Focused pull requests.
- Automated tests for new functionality.
- Documentation updates.
- Security review for delivery or endpoint changes.
- Compatibility with existing public contracts.
- Respect for Oqtane conventions.

The project should remain maintainer-led while welcoming independent contributions.

---

## 17. Phase 4 outcome

Phase 4 changes Webhook Hub from an implemented integration infrastructure into an accessible developer capability.

A third-party Oqtane developer should be able to:

- Install the abstractions package.
- Define and register business events.
- Publish events through a stable contract.
- Test their implementation independently.
- Install Webhook Hub to provide runtime delivery.
- Configure subscriptions and secure endpoints.
- Verify delivery and diagnose problems.

**The intended result is a project that other developers can adopt, extend and contribute to without depending on the original implementation team.**


## 18. Phase 4 verification record

**Date:** 2026-12-22
**Environment:** Windows 11, .NET SDK 11.0.100, Oqtane 11.0.1, SQL Server LocalDB

| Check | Result |
|---|---|
| `dotnet build StudioElf.Module.WebhookHub.slnx` | Succeeded, 0 warnings, 0 errors |
| `dotnet test Tests/StudioElf.Module.WebhookHub.Tests.csproj` | 283 passed, 0 failed, 0 skipped |
| Package verification (`scripts/verify-packages.ps1`) | Passed: Abstractions and Testing packages packed, metadata and contents validated, forbidden dependencies rejected, local feed consumer compiled examples against the package |
| Package contents | `StudioElf.WebhookHub.Abstractions` 1.0.0 has no package dependencies; `StudioElf.WebhookHub.Testing` 1.0.0 depends only on Abstractions |
| Developer documentation | Getting started, event naming, payload design, testing, integration examples, package reference, integration template, HMAC verification and security documents present |
| Examples | Minimal publisher, business module with multiple event types, receiver verification helper and integration template documented and compiled against the local package feed |
| Event discovery | Optional registration metadata implemented and displayed in subscription administration; schema versions and metadata exposed through `types` API |
| Endpoint testing | Diagnostic test requests use existing transport, destination validation and HMAC signing; reserved test event type; no delivery record mutation; permission and audit enforced; sanitised result verified |
| Database migrations | Unchanged from Phase 3: `01.00.00.00` through `01.00.00.03` applied; module version `1.0.0.3` |
| CI | `build.yml` includes package verification; `publish-packages.yml` packages on phase tags, releases or manual dispatch and publishes to NuGet.org when `NUGET_API_KEY` is configured. GitHub Actions runs remain blocked by account billing lock |

**Phase 4 status:** Implementation complete.

Known gaps and deferred items:

- No NuGet.org publication has been performed because no `NUGET_API_KEY` credential is configured; local package feed verification passed.
- Browser automation is not included; administration UI changes are verified by build, tests and API smoke.
- `publish-packages.yml` and `build.yml` run verification locally but GitHub Actions execution remains pending resolution of the GitHub account billing lock.

---

**StudioElf Webhook Hub**  
*Reliable event delivery for the Oqtane ecosystem.*
