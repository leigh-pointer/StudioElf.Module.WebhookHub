# StudioElf Webhook Hub
_StudioElf.Module.WebhookHub_

**Reliable event delivery for the Oqtane ecosystem.**

StudioElf Webhook Hub is an open-source integration infrastructure project designed to provide a reusable event publishing and webhook delivery mechanism for [Oqtane](https://www.oqtane.org/).

It aims to make it straightforward for Oqtane framework components and independently developed modules to publish business events to external systems without each module having to implement its own webhook infrastructure.

**Project status:** Phase 2 complete - endpoints, subscriptions, background delivery engine, retries, attempt history and basic administration UI implemented. Native Oqtane event integration and Phase 3 security remain planned.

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

The planned architecture separates event publishing from event processing and external delivery.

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
        Event Outbox
              |
       Delivery Engine
              |
     Subscription Matching
              |
       Endpoint Security
              |
       HTTP Delivery
              |
     +--------+--------+
     |        |        |
    CRM      ERP    Automation
```

The publishing contract is intentionally independent of the Hub implementation. This allows other implementations and future event consumers to use the same abstraction.

Phase 1 implements the publishing contract, event registry, event envelope and durable event capture. The delivery components shown above remain planned.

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
| `StudioElf.WebhookHub.Abstractions`  | Event contracts and publishing abstractions        | Phase 1 implemented |
| `StudioElf.Module.WebhookHub`        | Oqtane module and Hub implementation               | Phase 1 implemented |
| `StudioElf.Module.WebhookHubExample` | Example demonstrating independent event publishing | Phase 1 implemented |
| `StudioElf.Module.WebhookHub.Tests`  | Automated tests                                    | Phase 1 implemented |

The final solution structure will follow the conventions of the relevant Oqtane module template.

### **Current implementation status**

Phase 1 is complete. See [docs/event-publishing.md](docs/event-publishing.md) for developer documentation.

**Implemented**

- Independent event publishing contract for Oqtane modules.
- Explicit event type registration.
- Standard event envelope with unique identity, UTC timestamp, site and module context and schema version.
- Durable event capture and persistence with site-scoped reads.
- Example publisher demonstrating abstraction-only integration.
- Automated unit and persistence tests.

**Planned**

- Persistent delivery outbox and asynchronous webhook delivery.
- Configurable endpoint subscriptions.
- Retry policies and delivery tracking.
- HMAC request signing and endpoint security.
- Administration dashboard and diagnostics.
- Developer SDK and additional integration examples.
- Inbound webhooks and advanced event filtering.


## Development roadmap

### Phase 1: Foundation

- Establish the repository and architecture.
- Define the independent event publishing contract.
- Implement the event envelope and event registry.
- Implement initial event capture and persistence.
- Provide an example module demonstrating event publishing.
- Add automated tests and developer documentation.

### Phase 2: Reliable delivery

- Persistent event outbox.
- Endpoint and subscription management.
- Asynchronous delivery engine.
- Retry policies and exponential backoff.
- Delivery status and failure tracking.

### Phase 3: Security and administration

- HMAC-SHA256 request signing.
- Secure secret management.
- Endpoint validation and SSRF protection.
- Site-aware permissions.
- Administration dashboard and delivery history.

### Phase 4: Developer experience

- Reusable developer SDK.
- Integration examples.
- Event discovery and documentation.
- Testing utilities and endpoint diagnostics.

### Phase 5: Advanced capabilities

- Advanced event filtering.
- Delivery concurrency and rate limiting.
- Dead-letter event management.
- Event replay and redelivery.
- Inbound webhook support.
- Additional integration capabilities.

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
