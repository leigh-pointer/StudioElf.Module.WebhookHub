# Integration Examples

The repository contains five integration examples. Each references only the public
abstractions, its own BCL dependencies or the Oqtane framework, never Hub implementation
projects.

## Example A: Minimal publisher

Project: `Example/`

- `ContactCreatedEvent`: business event payload.
- `ContactCreatedEventRegistration`: descriptor with event type `contact.created`,
  schema version 1 and descriptive metadata.
- `ContactService`: injects `IWebhookEventPublisher`, validates the business operation and
  publishes with cancellation propagation.

Use this as the smallest starting point.

## Example B: Business module integration

Project: `Examples/Business/`

`HelpdeskTicketService` demonstrates:

- A service performing business operations (`CreateTicketAsync`, `CloseTicketAsync`).
- Input validation that fails before any event is published.
- Publishing after the business operation succeeds.
- Business-specific payloads (`TicketCreatedEvent`, `TicketClosedEvent`) with UTC
  timestamps.
- Optional module context (`WebhookEventPublishContext`).
- Cancellation token propagation.

### Persistence guarantee

The business operation and event capture are **not** one transaction. Webhook Hub is not a
transactional outbox with the publishing module's business transaction. The example
completes the business operation before publishing. If publishing throws, the business
operation is not rolled back and the event may not be captured. Modules that require
stronger guarantees should apply their own retry or compensation strategy.

## Example C: Multiple event types

Also in `Examples/Business/`.

`HelpdeskEventRegistrations.CreateAll()` registers two event types:

- `helpdesk.ticket.created` (schema version 1)
- `helpdesk.ticket.closed` (schema version 1)

Each descriptor includes `DisplayName`, `Description` and `Publisher` metadata that is
visible in subscription administration.

## Example D: Consumer integration

Project: `Examples/Receiver/`

`WebhookReceiverExample` demonstrates the receiving side:

- `WebhookSignatureVerifier`: HMAC-SHA256 verification over exact request bytes, timestamp
  tolerance (default five minutes), constant-time comparison and malformed header handling.
- `IWebhookIdempotencyStore`: EventId idempotency contract.
- `InMemoryWebhookIdempotencyStore`: illustrative only; production receivers must use
  durable shared storage.
- `WebhookReceiverExample`: returns `Accepted`, `Duplicate`, `BadRequest` or `Unauthorized`
  and acknowledges duplicate EventId values so the Hub stops retrying.

See [hmac-verification.md](hmac-verification.md) for the ASP.NET Core minimal API version.

## Example E: Make Oqtane Events Actionable (implemented)

Specification and verification: [Examples/OqtaneEvents/Make Oqtane Events Actionable.md](../Examples/OqtaneEvents/Make%20Oqtane%20Events%20Actionable.md)

Getting started: [Examples/OqtaneEvents/README.md](../Examples/OqtaneEvents/README.md)

Documentation: [oqtane-events-example.md](oqtane-events-example.md)

Native Oqtane framework events are captured through an `IEventSubscriber` and delivered
through the existing Hub pipeline:

- Example Oqtane module: `Examples/OqtaneEvents/StudioElf.Module.WebhookHub.OqtaneEvents/`
  (`StudioElf.Module.WebhookHub.OqtaneEvents`).
  - Captures `Create`, `Update`, `Delete`, `Login`, `Logout` and `Download`; ignores
    `Refresh` and `Reload`.
  - Publishes registered event type `oqtane.framework.event` (schema version 1) with a
    reference-only payload (tenant, site, entity, action, occurrence time).
  - Uses an isolated scope and `IServiceScopeFactory`; performs no direct database access
    or HTTP requests.
  - Builds as an installable Oqtane module package.
- Independent receiver application:
  `Examples/OqtaneEvents/StudioElf.WebhookHub.EventReceiver/`
  (`StudioElf.WebhookHub.EventReceiver`).
  - ASP.NET Core receiver endpoint with HMAC verification, timestamp tolerance, EventId
    idempotency, execution recording and a server-rendered execution history interface.
  - References no Oqtane assemblies; reuses `Examples/Receiver` verification helpers.
- Demonstration guide: [oqtane-events-demo.md](oqtane-events-demo.md).

This is a separate example module, not part of the core Webhook Hub module. It reuses the
existing capture, subscription matching, durable delivery, retry, HMAC signing and
destination validation pipeline.

## Integration template

See [integration-template.md](integration-template.md) for a reusable module structure.

## Verification

All examples are compiled against the locally packed `StudioElf.WebhookHub.Abstractions`
package by `scripts/verify-packages.ps1`. They do not reference `StudioElf.Module.WebhookHub`.
