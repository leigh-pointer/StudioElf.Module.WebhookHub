# Integration Examples

The repository contains four practical integration examples. Each references only the
public abstractions or its own BCL dependencies, never Hub implementation projects.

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

## Integration template

See [integration-template.md](integration-template.md) for a reusable module structure.

## Verification

All examples are compiled against the locally packed `StudioElf.WebhookHub.Abstractions`
package by `scripts/verify-packages.ps1`. They do not reference `StudioElf.Module.WebhookHub`.
