# StudioElf Webhook Hub
_StudioElf.Module.WebhookHub_

**Reliable event delivery for the Oqtane ecosystem.**

StudioElf Webhook Hub is an open-source integration infrastructure project designed to provide a reusable event publishing and webhook delivery mechanism for [Oqtane](https://www.oqtane.org/).

It aims to make it straightforward for Oqtane framework components and independently developed modules to publish business events to external systems without each module having to implement its own webhook infrastructure.

**Project status:** Phases 1-4 complete plus the native Oqtane events example (Example E). Event publishing, reliable delivery, security, administration, developer packages and native Oqtane framework event integration example are implemented; Phase 5 capabilities remain planned. Start with [docs/developer-getting-started.md](docs/developer-getting-started.md) or [docs/oqtane-events-example.md](docs/oqtane-events-example.md).

---

## The problem

Oqtane modules often need to communicate with external applications and services.

Examples include:

- A CRM notifying an external marketing platform when a contact is created.
- An order management module notifying an ERP when an order is submitted.
- A helpdesk module notifying an external service when a ticket changes.
- A workflow system triggering automation when a business event occurs.

Without shared infrastructure, individual modules may need to implement endpoint configuration, authentication, HTTP delivery, retry handling, logging and diagnostics independently.

Webhook Hub aims to provide these capabilities through a common, extensible architecture.

## The vision

The central design principle is:

> Modules publish events. The Hub manages delivery.

A module should not need to know which external systems consume its events, where those systems are hosted or how delivery is managed.

Instead, modules publish events through a small, independent publishing contract. Webhook Hub handles event processing and, ultimately, reliable delivery to configured destinations.

## Architecture

The architecture separates event publishing from event processing and external delivery.

```text
       Oqtane Framework
              |
       Oqtane Modules
              |
              v
    Event Publishing Contract
              |
              v
       Webhook Hub
              |
     Event Registry
              |
    Event Capture and Envelope
              |
  Durable Event Store and Queue
              |
       Delivery Worker
              |
   Subscription Matching
   Destination Security
   HMAC Request Signing
   Retry and Lease Recovery
              |
     +--------+--------+
     |        |        |
    CRM      ERP    Automation
```

The publishing contract is intentionally independent of the Hub implementation. This allows other implementations and future event consumers to use the same abstraction.

Phases 1 to 3 implement the publishing contract, registry, envelope, capture, durable
delivery queue, background delivery worker, retries and recovery, administration,
HMAC-SHA256 signing, secret protection and outbound destination security. Native Oqtane
event integration is the next planned workstream.

## Key objectives

The project is being developed around the following objectives:

- **Independent event publishing:** Modules can publish events without depending on the Hub implementation.
- **Durable event processing:** Events should survive application restarts.
- **Reliable delivery:** Asynchronous processing, retries and delivery tracking.
- **Security:** Protected secrets, signed requests and endpoint validation.
- **Extensibility:** Support for framework events and independently developed module events.
- **Site isolation:** Respect Oqtane's multi-site architecture and security boundaries.
- **Developer experience:** Make event publishing straightforward for Oqtane module developers.
- **Observability:** Provide administrators with meaningful delivery status and diagnostics.

## Technology

The project is built for the Oqtane modular application platform and the Microsoft .NET ecosystem.

The implementation will follow established Oqtane conventions for:

- Module architecture and lifecycle.
- Dependency injection and service registration.
- Persistence and data access.
- Background processing.
- Permissions and site isolation.
- Logging and diagnostics.
- Client and server responsibilities.

The current supported versions are Oqtane 11.0.1 and .NET 11.0.

## Building and testing

### Prerequisites

- .NET SDK 11.0.
- Oqtane 11.0.1 framework source checked out beside this repository as `../oqtane.framework` and built in Debug. The module compiles against the assemblies in `oqtane.framework/Oqtane.Server/bin/Debug/net11.0`.
- If the framework lives elsewhere, override `OqtaneFrameworkPath` or `OqtaneFrameworkBinPath`, for example:
  `dotnet build StudioElf.Module.WebhookHub.slnx -p:OqtaneFrameworkPath=C:\src\oqtane.framework`.
- The packaging scripts honour the `OQTANE_FRAMEWORK_PATH` environment variable.

```text
dotnet build StudioElf.Module.WebhookHub.slnx
dotnet test Tests/StudioElf.Module.WebhookHub.Tests.csproj
```

GitHub Actions builds Oqtane `v11.0.1`, the solution and the tests on every push and pull request (`.github/workflows/build.yml`).

## Project structure

The intended solution separates the reusable abstractions from the Oqtane module implementation.

| Project                              | Responsibility                                     | Status  |
| ------------------------------------ | -------------------------------------------------- | ------- |
| `StudioElf.WebhookHub.Abstractions`  | Publishable event contracts and abstractions       | Phases 1 and 4 complete |
| `StudioElf.WebhookHub.Testing`       | Optional recording publisher for publisher tests   | Phase 4 complete |
| `StudioElf.Module.WebhookHub`        | Oqtane module and Hub implementation               | Phases 1-4 complete |
| `StudioElf.Module.WebhookHubExample` | Minimal example publisher                          | Phase 4 complete |
| `Examples/Business`                  | Business module integration with multiple events   | Phase 4 complete |
| `Examples/Receiver`                  | Receiver verification and idempotency example      | Phase 4 complete |
| `Examples/OqtaneEvents`              | Native Oqtane events module and receiver example   | Implemented (Example E) |
| `StudioElf.Module.WebhookHub.Tests`  | Automated tests                                    | Phases 1-4 complete |

The solution follows the conventions of the Oqtane external module template.

### **Current implementation status**

Phases 1 to 4 are complete. Start with
[docs/developer-getting-started.md](docs/developer-getting-started.md). See also
[docs/event-publishing.md](docs/event-publishing.md),
[docs/security.md](docs/security.md) and
[docs/hmac-verification.md](docs/hmac-verification.md).

**Implemented**

- Independent event publishing contract, explicit event registration with optional
  descriptive metadata, and standard event envelope.
- Durable event capture and persistence with site-scoped reads.
- Endpoint and subscription management, subscription matching and atomic delivery
  record creation.
- Background delivery worker with atomic lease claiming, expired-lease recovery and
  multi-instance safety.
- Response classification, bounded exponential backoff with deterministic jitter,
  Retry-After handling, maximum attempts and attempt history.
- HMAC-SHA256 request signing and receiver verification documentation.
- Protected endpoint secrets using ASP.NET Core Data Protection, one-time presentation
  and rotation.
- Outbound destination security: HTTPS, port allow-list, prohibited IP ranges, DNS and
  connect-time validation, redirects and proxy disabled.
- Capability-based Oqtane permissions and site isolation.
- Administration UI for endpoints, subscriptions, secrets, delivery history and attempt
  diagnostics, with filtering, pagination, automatic live refresh, source metadata
  (publisher, site, module, reference entity/action) and opt-in gated payload inspection
  for development.
- Manual retry of eligible failed deliveries and per-site Clear All for delivery history.
- Distributable `StudioElf.WebhookHub.Abstractions` package, optional
  `StudioElf.WebhookHub.Testing` package, event naming and payload design conventions,
  practical examples, integration template and endpoint test diagnostics.
- Native Oqtane events example (Example E): installable Oqtane module with
  `IEventSubscriber` publishing `oqtane.framework.event`, process-wide capture filter
  (`WebhookHub:OqtaneEvents` actions/entities allow-list), plus an independent receiver
  application with HMAC verification, idempotency and execution history. See
  [docs/oqtane-events-example.md](docs/oqtane-events-example.md).
- Automated unit, persistence and integration tests (320 passing locally), local
  package-feed verification and example module package build.

**Planned**

- Inbound webhooks and advanced event filtering.
- Rate limiting, advanced dead-letter management and historical event replay.
- Operational health endpoints and advanced monitoring.


## Development roadmap

### Phase 1: Foundation - complete

- Independent event publishing contract, event envelope, registry and durable capture.
- Example publisher library and automated tests.

### Phase 2: Reliable delivery - complete

- Endpoint and subscription management, durable delivery queue and background delivery worker.
- Atomic leasing, retry policies, exponential backoff and attempt tracking.

### Phase 3: Security and administration - complete

- HMAC-SHA256 request signing, protected endpoint secrets and rotation.
- Destination validation, SSRF and DNS rebinding protection.
- Capability permissions, site isolation, delivery diagnostics and manual retry.

### Phase 4: Developer experience - complete

- NuGet-ready Abstractions package and optional Testing package with local-feed validation.
- Event naming, payload versioning and payload design conventions.
- Registration metadata and discovery in subscription administration.
- Minimal, business module, multiple event type and receiver examples; integration template.
- Endpoint test requests using existing transport, signing and destination validation.

### Native Oqtane event integration - Example E complete

- Installable example module with `IEventSubscriber` capturing selected Oqtane
  `SyncEvent` actions and publishing `oqtane.framework.event`.
- Independent event receiver application with HMAC verification, EventId idempotency,
  execution history and sanitized diagnostics.
- Reuses the existing delivery pipeline and Phase 3 security controls.

### Phase 5: Advanced capabilities - planned

- Advanced filtering, rate limiting, dead-letter management, replay, inbound webhooks
  and additional transports.

The roadmap is evolutionary. Each phase will be informed by practical implementation experience and feedback from the Oqtane community.

## Delivery guarantees

The intended delivery model is **at-least-once delivery**.

External systems should therefore be designed to handle duplicate event deliveries through idempotency.

The project will not claim exactly-once delivery across independent external systems.

## Open source and project ownership

StudioElf Webhook Hub is an independent open-source project maintained by StudioElf.

It is intended as a contribution to the wider Oqtane ecosystem and is not an official Oqtane core project or an endorsed Oqtane product.

The project is designed to be useful to both StudioElf and third-party Oqtane module developers.

## Contributing

Contributions, suggestions and feedback from the Oqtane community are welcome.

Please use GitHub Issues to report problems, suggest improvements or discuss proposed functionality.

Contribution guidelines will be added as the project develops.

## Licence

Released under the MIT Licence. See [LICENSE](LICENSE) for details.

---

**StudioElf**

*Curious. Ambitious. Humble. Hungry.*
