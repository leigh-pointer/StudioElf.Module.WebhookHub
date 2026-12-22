# Payload Design

Event payloads should carry the business-relevant facts a consumer needs, not internal
database entities.

## Guidance

- Prefer stable business identifiers (`ContactId`, `TicketId`) over surrogate keys alone.
- Include only information consumers need.
- Avoid serializing navigation properties, ORM entities or framework database models.
- Avoid credentials, secrets, tokens and unnecessary personal data.
- Use explicit UTC timestamps (`DateTime` with `DateTimeKind.Utc`, or ISO 8601 UTC text).
- Document nullable and optional properties.
- Apply data minimisation and consider GDPR obligations for personal data.
- Use camel-case property names. Payloads are serialized with `System.Text.Json` web
  defaults, so C# `ContactId` becomes `contactId`.
- Keep property names and types stable within a schema version.

## Good example

```csharp
public sealed class TicketCreatedEvent
{
    public int TicketId { get; set; }

    public string Subject { get; set; } = string.Empty;

    public string Priority { get; set; } = "Normal";

    public DateTime CreatedUtc { get; set; }
}
```

Serialized payload:

```json
{
  "ticketId": 100,
  "subject": "Printer offline",
  "priority": "Normal",
  "createdUtc": "2026-12-22T12:00:00Z"
}
```

## Avoid

```csharp
// Do not publish ORM/framework entities or navigation graphs.
public sealed class BadPayload
{
    public MyModuleDbContext Database { get; set; }
    public User CreatedByUser { get; set; }
    public string PasswordHash { get; set; }
    public string SessionToken { get; set; }
    public List<TicketComment> Comments { get; set; }
}
```

Problems: database and framework coupling, sensitive data, large payloads and accidental
exposure of internal structure.

## Personal data and data minimisation

- Include only the minimum personal data required by consumers.
- Prefer identifiers over names and email addresses where consumers can resolve details
  through an authorised API.
- Do not include secrets, authentication headers or session data.
- Webhook deliveries are signed but not encrypted in transit beyond HTTPS. Do not put
  sensitive data in destination URL query parameters either; destinations are visible to
  administrators and may appear in third-party logs.

## Timestamps

Use UTC consistently:

```csharp
CreatedUtc = DateTime.UtcNow
```

Avoid `DateTime.Now` and local conversions in payloads.

## Versioning

See [event-naming.md](event-naming.md) for schema version rules and compatible evolution.
