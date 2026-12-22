# Business Module Integration Example

This example demonstrates a realistic Oqtane business module integration with two event
types (`helpdesk.ticket.created` and `helpdesk.ticket.closed`).

## What it shows

- A service performing business operations with input validation.
- Publishing an event only after the business operation succeeds.
- Business-specific event payloads with UTC timestamps.
- Cancellation token propagation and optional `ModuleId` context.
- Multiple registered event types with descriptive metadata.
- No dependency on Hub repositories, database entities, delivery, signing or secrets.

## Registration

```csharp
services.AddSingleton(HelpdeskEventRegistrations.CreateTicketCreated());
services.AddSingleton(HelpdeskEventRegistrations.CreateTicketClosed());
```

## Publishing and persistence guarantee

The business operation and event capture are **not** in one transaction. Webhook Hub does
not provide a transactional outbox with the publishing module's business transaction.
The example completes the business operation before publishing. If publishing throws, the
business operation is not rolled back and the event may not be captured. Modules that
require delivery of an event alongside state changes should apply their own retry or
compensation approach.

## Required package

Published modules reference `StudioElf.WebhookHub.Abstractions` only. Webhook Hub must be
installed at runtime to provide `IWebhookEventPublisher`.
