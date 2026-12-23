# Oqtane Framework Event Payload

## Event registration

| Field | Value |
|---|---|
| Event type | `oqtane.framework.event` |
| Schema version | 1 |
| Payload CLR type | `OqtaneFrameworkEvent` |
| Display name | Oqtane framework event |
| Publisher | `StudioElf.Module.WebhookHub.OqtaneEvents` |

Registration uses the standard `WebhookEventRegistration` descriptor. The action is
carried in the payload rather than creating a separate event type for each framework
action.

## Payload

```json
{
  "tenantId": 1,
  "siteId": 2,
  "entityName": "Page",
  "entityId": 15,
  "action": "Update",
  "occurredUtc": "2026-12-22T12:00:00Z"
}
```

| Property | Type | Source |
|---|---|---|
| `tenantId` | int | `SyncEvent.TenantId` |
| `siteId` | int | `SyncEvent.SiteId` |
| `entityName` | string | `SyncEvent.EntityName` |
| `entityId` | int | `SyncEvent.EntityId` |
| `action` | string | `SyncEvent.Action` |
| `occurredUtc` | DateTime UTC | `SyncEvent.ModifiedOn` |

## Delivered envelope

The Hub wraps the payload in the standard event envelope:

```json
{
  "eventId": "2f5b1c1e-4a93-4f9f-8b0f-1b4f7f0c8b21",
  "eventType": "oqtane.framework.event",
  "occurredUtc": "2026-12-22T12:00:00Z",
  "siteId": 2,
  "moduleId": null,
  "schemaVersion": 1,
  "payload": {
    "tenantId": 1,
    "siteId": 2,
    "entityName": "Page",
    "entityId": 15,
    "action": "Update",
    "occurredUtc": "2026-12-22T12:00:00Z"
  }
}
```

## Payload rules

- Values originate from the framework `SyncEvent` and are not fabricated.
- No entity is retrieved or serialized. The payload is reference-only.
- No passwords, tokens, secrets or unnecessary personal data are included.
- `occurredUtc` is preserved from the framework event and normalized to UTC.
- Setting events use synthetic entity names such as `SiteSetting` or `PageSetting` and
  the `EntityId` is the setting identifier, not the owning entity identifier.
- `ModuleId` and publisher metadata are not authorization identities.
- Schema changes follow [event-naming.md](event-naming.md).

## Validation

The receiver validates required envelope and payload fields:

- `eventId` is a non-empty GUID.
- `eventType` equals `oqtane.framework.event`.
- `tenantId > 0`, `siteId > 0`.
- `entityName` and `action` are non-empty.
- `entityId` is an integer.
- `occurredUtc` is a valid date/time.
- `action` is one of `Create`, `Update`, `Delete`, `Login`, `Logout`, `Download`.
