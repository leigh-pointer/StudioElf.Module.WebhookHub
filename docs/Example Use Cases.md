

# StudioElf Webhook Hub
## Example Use Cases

**Reliable event delivery for the Oqtane ecosystem.**

## 1. Introduction

Modern applications rarely operate in isolation. An Oqtane installation may contain several modules responsible for CRM, e-commerce, helpdesk, membership, content management, or business workflows.

These modules often need to communicate with external systems. A CRM may need to notify a marketing platform when a contact is created. An order management module may need to notify an ERP system when an order is placed. A helpdesk may need to trigger an external workflow when a ticket is escalated.

Without a shared infrastructure, every module developer has to solve the same problems:

- HTTP communication and authentication.
- Retry handling and transient failures.
- Secure delivery of sensitive information.
- Delivery tracking and diagnostics.
- Managing multiple external destinations.
- Handling changes to external services.

**StudioElf Webhook Hub provides a reusable event delivery infrastructure for Oqtane.**

A module publishes an event. The Hub takes responsibility for matching subscriptions, queuing deliveries, securing outbound requests, retrying failures, and recording delivery history.

This allows developers to concentrate on business functionality rather than repeatedly implementing integration infrastructure.

## 2. What does the Hub do?

At a high level, the Hub provides a consistent path from an Oqtane module to one or more external systems.

```mermaid
flowchart TD
    A["Oqtane business module"] --> B["Publish business event"]
    B --> C["StudioElf Webhook Hub"]
    C --> D["Validate and register event"]
    D --> E["Persist event"]
    E --> F["Match subscriptions"]
    F --> G["Create durable deliveries"]
    G --> H["Background delivery worker"]
    H --> I["Validate destination"]
    I --> J["Sign HTTP request"]
    J --> K["External system"]
    H --> L["Delivery history and diagnostics"]
```

The publishing module does not need to know which external systems are subscribed to its events. It simply publishes an event through the Hub's abstraction.

The Hub handles the delivery process independently.

## 3. Example use cases

### 3.1 CRM contact synchronisation

**Scenario**

A business uses an Oqtane CRM to manage contacts, but also uses an external marketing platform, customer data warehouse, or sales system.

When a contact is created or updated, those systems need to receive the relevant information.

**Without the Hub**

The CRM developer needs to implement and maintain separate integrations, including authentication, HTTP communication, retries, error handling, and logging.

**With the Hub**

The CRM publishes a contact event. The Hub delivers it to every matching subscriber.

```mermaid
flowchart TD
    A["CRM contact created or updated"] --> B["Publish contact event"]
    B --> C["StudioElf Webhook Hub"]
    C --> D["Subscription matching"]
    D --> E["Marketing platform"]
    D --> F["ERP or sales system"]
    D --> G["Customer data warehouse"]
    E --> H["Independent delivery status"]
    F --> H
    G --> H
```

**Business benefits**

- Contact data can be shared with multiple systems.
- New integrations can be added without changing the CRM.
- Failed deliveries can be retried.
- Administrators can inspect delivery history.
- Each destination can be managed independently.

### 3.2 Order management and ERP integration

**Scenario**

An Oqtane e-commerce or order management module processes customer orders. An external ERP system needs to know when an order is placed, updated, or cancelled.

**Example events**

- `order.created`
- `order.updated`
- `order.cancelled`
- `order.payment.completed`

**With the Hub**

The order module publishes the relevant event. The Hub routes it to the ERP integration or any other subscribed system.

**Business benefits**

- Decouples order processing from ERP availability.
- Avoids embedding ERP-specific integration logic in the order module.
- Provides delivery tracking and retry handling.
- Allows additional destinations to subscribe later.

The Hub provides durable delivery after an event has been captured. It does not provide a transactional outbox spanning the originating module's business transaction and the Hub database. Applications requiring that stronger guarantee need to design for it separately.

### 3.3 Helpdesk automation

**Scenario**

An Oqtane Helpdesk module manages customer support tickets. Other systems need to react when tickets are created, assigned, escalated, or resolved.

**Example events**

- `ticket.created`
- `ticket.assigned`
- `ticket.escalated`
- `ticket.resolved`

**Potential integrations**

- Send a notification to Microsoft Teams or another messaging platform.
- Create a task in an external project management system.
- Notify a customer communication platform.
- Trigger a business process in an automation service.
- Update a customer record in a CRM.

**Business benefits**

The Helpdesk remains focused on support operations. Integration logic is handled by the Hub, and additional subscribers can be configured without adding more bespoke HTTP integrations to the Helpdesk module.

### 3.4 Business process and workflow automation

**Scenario**

A business wants to initiate processes when something important happens in Oqtane.

For example, a new customer registration might trigger a sequence of actions across multiple systems.

**Example workflow**

1. A customer registers on the website.
2. The registration module publishes an event.
3. The Hub delivers the event to subscribed systems.
4. A CRM creates or updates the customer record.
5. A marketing platform starts an onboarding sequence.
6. An internal workflow system creates a follow-up task.

**Business benefits**

- One event can initiate several independent processes.
- The originating module does not need to understand the workflow.
- Integrations can evolve independently.
- Delivery outcomes can be inspected centrally.

### 3.5 Membership and subscription management

**Scenario**

An Oqtane membership module manages subscriptions, renewals, cancellations, and membership status.

External systems need to react to those changes.

**Example events**

- `membership.created`
- `membership.renewed`
- `membership.cancelled`
- `membership.expired`

**Potential integrations**

- Update access in another application.
- Notify a billing or finance system.
- Trigger customer communications.
- Update reporting and analytics platforms.

**Business benefits**

The membership module publishes business events without being coupled to every external system that needs to consume them.

### 3.6 Content publishing and digital experiences

**Scenario**

An Oqtane content module publishes articles, pages, or other digital content. External systems may need to be informed when content changes.

**Example events**

- `content.published`
- `content.updated`
- `content.unpublished`

**Potential integrations**

- Trigger an external search index update.
- Notify a content distribution platform.
- Update a separate digital experience.
- Initiate a content review or approval workflow.

**Business benefits**

Content publishing becomes an integration point without requiring the content module to manage each destination individually.

### 3.7 Monitoring and operational notifications

**Scenario**

An Oqtane application needs to notify external monitoring or operational systems when important events occur.

**Example events**

- A critical business operation fails.
- A workflow requires intervention.
- A scheduled process completes.
- An important administrative action occurs.

**Potential integrations**

- Operational dashboards.
- Alerting and notification platforms.
- Centralised logging services.
- Incident management systems.

The Hub can deliver events to these systems while maintaining a record of delivery attempts and outcomes.

## 4. One event, multiple destinations

One of the most important benefits of the Hub is that the publishing module does not need to know how many external systems are interested in an event.

A single event can have several independent subscribers.

```mermaid
flowchart TD
    A["Oqtane module"] --> B["Publish event"]
    B --> C["StudioElf Webhook Hub"]
    C --> D["Subscription matching"]
    D --> E["Marketing platform"]
    D --> F["ERP system"]
    D --> G["Workflow engine"]
    D --> H["Analytics platform"]
    E --> I["Independent delivery"]
    F --> I
    G --> I
    H --> I
```

Each matching subscription results in its own delivery record.

This means:

- A failure at one destination does not prevent delivery to another.
- Each destination has its own delivery status and attempt history.
- New subscribers can be added without changing the publishing module.
- Administrators can manage subscriptions independently.

This is a key architectural advantage over integrations built directly into individual modules.

## 5. Reliable delivery and failure recovery

External systems are not always available. Networks fail, services become overloaded, and endpoints occasionally return errors.

A webhook mechanism that simply sends an HTTP request and forgets about it is not sufficient for important business integrations.

The Hub provides a durable delivery pipeline with background processing, retry handling, attempt history, and lease recovery.

```mermaid
flowchart TD
    A["Delivery queued"] --> B["Worker claims delivery"]
    B --> C["Send HTTP request"]
    C --> D{"HTTP outcome"}
    D -->|"2xx"| E["Mark succeeded"]
    D -->|"408, 429, 5xx or network failure"| F["Retry policy"]
    D -->|"Other 4xx"| G["Mark failed"]
    F --> H{"Attempts remaining?"}
    H -->|"Yes"| I["Schedule retry"]
    I --> A
    H -->|"No"| J["Mark failed"]
    B --> K["Lease expires unexpectedly"]
    K --> L["Recover abandoned delivery"]
    L --> A
```

**What this means in practice**

- Deliveries are stored before background processing.
- Temporary failures can be retried.
- Retry scheduling uses bounded exponential backoff and jitter.
- `Retry-After` is respected where applicable.
- Delivery attempts are recorded.
- Expired processing leases allow abandoned work to be recovered.
- Administrators can inspect delivery history and retry eligible failed deliveries manually.

The delivery model is **at-least-once**, not exactly-once. A destination may receive the same event more than once, so receiving applications should use the event identifier to implement idempotent processing.

## 6. Example: CRM integration from beginning to end

Consider a CRM module that needs to notify a marketing platform and an ERP system when a new contact is created.

```mermaid
sequenceDiagram
    actor User
    participant CRM as Oqtane CRM
    participant Hub as Webhook Hub
    participant Worker as Delivery Worker
    participant Marketing as Marketing Platform
    participant ERP as ERP System

    User->>CRM: Create contact
    CRM->>CRM: Save contact
    CRM->>Hub: Publish contact.created
    Hub->>Hub: Validate and persist event
    Hub->>Hub: Match subscriptions
    Hub->>Hub: Create delivery records
    Hub-->>CRM: Event accepted

    Worker->>Hub: Claim pending deliveries
    Hub-->>Worker: Delivery records

    Worker->>Marketing: Signed HTTP request
    Marketing-->>Worker: HTTP response
    Worker->>Hub: Record delivery outcome

    Worker->>ERP: Signed HTTP request
    ERP-->>Worker: HTTP response
    Worker->>Hub: Record delivery outcome

    User->>Hub: Inspect delivery history
    Hub-->>User: Show delivery status and attempts
```

**The important distinction**

The CRM does not send requests directly to the marketing platform or ERP system. It publishes an event to the Hub.

The Hub owns the delivery lifecycle, including the independent outcome of each destination.

This keeps the CRM simpler and makes future integrations easier to introduce.

## 7. Developer benefits

The Hub is designed to reduce repeated integration work across Oqtane modules.

| Responsibility | Bespoke integration | Using the Hub |
|---|---|---|
| Event publishing | Implement per integration | Publish through a shared abstraction |
| HTTP delivery | Implement and maintain | Managed by the Hub |
| Authentication | Implement per integration | Managed endpoint signing |
| Retry handling | Implement per integration | Shared retry infrastructure |
| Delivery history | Build custom logging | Centralised delivery diagnostics |
| Multiple destinations | Add more integration code | Configure subscriptions |
| Failure recovery | Build custom recovery | Durable queue and leases |
| Testing | Build custom test infrastructure | Optional publisher testing package |

The module developer remains responsible for defining meaningful business events and their payloads. The Hub provides the infrastructure for delivering those events.

## 8. Administrator benefits

The Hub also provides operational value to Oqtane administrators.

- Manage webhook endpoints.
- Configure subscriptions.
- Protect endpoint secrets.
- Inspect delivery history.
- Review individual delivery attempts.
- Filter and paginate delivery records.
- Test endpoint connectivity.
- Retry eligible failed deliveries.
- Understand whether integrations are succeeding or failing.

Instead of requiring a developer to inspect custom logs or debug bespoke integration code, administrators have a consistent place to investigate delivery activity.

## 9. Security and reliability

Webhook delivery introduces security considerations because the Hub sends data to external destinations.

The current implementation includes:

- HMAC-SHA256 request signing.
- Protected endpoint secrets using ASP.NET Core Data Protection.
- One-time presentation of secrets and secret rotation.
- HTTPS enforcement by default.
- Destination port restrictions.
- Prohibited IP range validation.
- DNS and connect-time destination validation.
- Redirects and proxy use disabled.
- Capability-based Oqtane permissions.
- Site-level data isolation.

These controls help protect outbound delivery and reduce the risk of unsafe destinations and unauthorised access.

Receiving systems should verify the signature against the exact request body, validate timestamps, and use event identifiers to prevent duplicate processing.

## 10. What the Hub changes for Oqtane developers

The biggest benefit is not simply that the Hub can send webhooks.

It provides a common integration capability that Oqtane modules can reuse.

```mermaid
flowchart LR
    subgraph Before["Without shared infrastructure"]
        A1["CRM"] --> B1["Custom HTTP"]
        A2["Helpdesk"] --> B2["Custom HTTP"]
        A3["Orders"] --> B3["Custom HTTP"]
        B1 --> C1["Custom retries and logs"]
        B2 --> C2["Custom retries and logs"]
        B3 --> C3["Custom retries and logs"]
    end

    subgraph After["With StudioElf Webhook Hub"]
        A4["CRM"] --> D["Publish event"]
        A5["Helpdesk"] --> D
        A6["Orders"] --> D
        D --> E["Shared delivery infrastructure"]
        E --> F["Security"]
        E --> G["Retries"]
        E --> H["Diagnostics"]
        E --> I["External systems"]
    end
```

Developers can focus on the events their modules need to publish, while the Hub provides the common delivery infrastructure.

## 11. Current capabilities and future possibilities

It is important to distinguish between implemented functionality and potential future extensions.

**Current capabilities**

- Event publishing abstraction and event registration.
- Standard event envelope and schema versioning conventions.
- Durable event capture and delivery queue.
- Subscription matching and delivery creation.
- Background delivery processing.
- Retry and recovery handling.
- HMAC request signing.
- Protected endpoint secrets and rotation.
- Outbound destination validation.
- Oqtane permissions and site isolation.
- Endpoint and subscription administration.
- Delivery history and attempt diagnostics.
- Manual retry of eligible failed deliveries.
- Developer abstractions and optional testing utilities.
- Integration examples and endpoint diagnostics.

**Potential future capabilities**

- Native integration with Oqtane framework events.
- Inbound webhooks.
- Advanced event filtering.
- Per-endpoint rate limiting.
- Advanced dead-letter management.
- Historical event replay.
- Advanced operational monitoring and health endpoints.

These future possibilities should not be confused with the current supported feature set.

## 12. When should you use the Hub?

The Hub is particularly useful when:

- An Oqtane module needs to notify one or more external systems.
- Multiple modules need a consistent integration mechanism.
- Delivery failures must be recoverable.
- Administrators need visibility into integration activity.
- Developers want to avoid maintaining bespoke HTTP delivery infrastructure.
- An Oqtane solution is evolving into a wider ecosystem of connected services.

It is not intended to replace every form of application integration. It is specifically designed to provide reliable outbound event delivery from Oqtane modules to external HTTP endpoints.

## 13. Getting started

A typical integration follows this approach:

1. Install StudioElf Webhook Hub in the Oqtane installation.
2. Add the `StudioElf.WebhookHub.Abstractions` package to the publishing module.
3. Define meaningful event names and payloads.
4. Register the events that the module publishes.
5. Publish events through `IWebhookEventPublisher`.
6. Configure endpoints and subscriptions in the Hub.
7. Trigger an event and inspect the resulting delivery history.
8. Implement signature verification and idempotent processing in the receiving system.

The Hub includes developer-facing documentation, examples, and optional testing utilities to help module developers adopt the publishing contract.

Repository: https://github.com/leigh-pointer/StudioElf.Module.WebhookHub

## 14. The bigger picture

Oqtane provides a modular application platform. Its modules can deliver significant business functionality independently, but business systems increasingly need to communicate beyond the boundaries of a single application.

StudioElf Webhook Hub provides a reusable integration layer for that purpose.

It allows Oqtane modules to publish business events without becoming tightly coupled to the systems that consume them.

For developers, that means less duplicated integration code.

For administrators, that means greater visibility and control.

For businesses, that means an Oqtane solution that can connect and evolve as their wider technology ecosystem grows.

**StudioElf Webhook Hub: Reliable event delivery for the Oqtane ecosystem.**

