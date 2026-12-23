# Event Naming and Schema Versioning

## Event naming convention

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

Reserved names:

- `studioelf.webhook.test` is reserved for administrative endpoint test requests. It is
  not a business event and must not be registered by modules.
- `oqtane.framework.event` is used by the delivered native Oqtane events example
  (Example E). Modules must not register or publish this event type.
- `oqtane.entity.changed` was reserved in the original feasibility design for the native
  Oqtane event bridge; the implemented example uses `oqtane.framework.event` instead.

This is a convention, not an enforced restriction. Use additional segments where needed,
for example `helpdesk.ticket.escalated.urgent`, while keeping the prefix stable.

## Registration

The `WebhookEventRegistration` descriptor is the authoritative source of event type,
schema version and optional metadata:

```csharp
new WebhookEventRegistration(
    typeof(TicketCreatedEvent),
    "helpdesk.ticket.created",
    schemaVersion: 1,
    displayName: "Ticket created",
    description: "Published after a helpdesk ticket is created.",
    publisher: "StudioElf.Module.Helpdesk");
```

- `EventType` and `SchemaVersion` appear in the event envelope.
- Optional metadata (`DisplayName`, `Description`, `Publisher`) is informational and
  appears in subscription administration. It is never used for authorization.
- Duplicate payload types or duplicate event type names fail deterministically at startup.

## Payload schema versioning

Rules:

1. New event types begin at schema version 1.
2. Compatible additive changes (new optional properties that consumers can ignore) may stay
   on the current version only when documented in release notes and consumer guidance.
3. Changes that alter the meaning, type or interpretation of existing fields require a new
   schema version.
4. Existing versions must not silently change meaning.
5. Consumers identify the schema version from the envelope's `schemaVersion`.
6. Breaking payload changes must be documented.

Envelope example:

```json
{
  "eventId": "2f5b1c1e-4a93-4f9f-8b0f-1b4f7f0c8b21",
  "eventType": "helpdesk.ticket.created",
  "occurredUtc": "2026-12-22T12:00:00Z",
  "siteId": 1,
  "moduleId": 17,
  "schemaVersion": 1,
  "payload": {
    "ticketId": 100,
    "subject": "Printer offline",
    "priority": "Normal",
    "createdUtc": "2026-12-22T12:00:00Z"
  }
}
```

## Evolving an event

### Compatible addition (option A, same version)

Adding an optional property that old consumers ignore can remain on version 1 if
documented. Consumers must tolerate unknown properties.

### Compatible addition (option B, new version)

Safer for meaningful changes: register a new descriptor version (`schemaVersion: 2`) for
the changed payload shape. Consumers can distinguish v1 and v2 from `schemaVersion`.

### Breaking change

Renaming, removing, retyping or changing the meaning of a field always requires a new
schema version. Publish a new payload type or updated payload type and register it under
the new schema version. Document migration expectations for subscribers.

### Event type rename

Do not rename a published event type in place. Register a new event type and retire the old
one with documentation so existing subscriptions can migrate.

## Discovery limitations

Registration is process-local configuration. Event types are discovered from descriptors
registered during application startup. Registrations are not synchronized dynamically across
application instances; all instances must load the same module assemblies and startup
configuration.
