# Verifying Webhook Signatures

StudioElf Webhook Hub signs every outbound webhook request with HMAC-SHA256 using the
destination endpoint's signing secret.

## Request headers

| Header | Purpose |
|---|---|
| `X-Webhook-Id` | Original event identity (GUID). |
| `X-Webhook-Timestamp` | UTC Unix timestamp in seconds when the request was signed. |
| `X-Webhook-Signature` | `sha256=<lowercase hexadecimal HMAC-SHA256>`. |
| `X-Webhook-Event-Id` | Legacy event identity header retained for compatibility. |
| `Content-Type` | `application/json`. |

The raw request body is the event envelope: `eventId`, `eventType`, `occurredUtc`,
`siteId`, `moduleId`, `schemaVersion` and `payload`.

## Signed message

```
<timestamp>.<exact request body bytes>
```

- `<timestamp>` is the value of `X-Webhook-Timestamp`, encoded as UTF-8.
- The separator is a single period (`.`).
- The body is the exact byte sequence transmitted by the Hub.
- The HMAC key is the endpoint signing secret, encoded as UTF-8.
- The Hub serializes the envelope once and uses the same bytes for both signing and transmission.

## Verification example (.NET)

The example is illustrative. It is not a Hub runtime dependency.

```csharp
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

app.MapPost("/webhooks/studioelf", async (
    HttpRequest request,
    IWebhookIdempotencyStore idempotency,
    IEndpointSecretProvider secrets) =>
{
    // 1. Read the exact raw request body bytes. Do not re-serialize parsed JSON.
    using var buffer = new MemoryStream();
    await request.Body.CopyToAsync(buffer);
    var body = buffer.ToArray();

    // 2. Read required headers.
    var eventId = request.Headers["X-Webhook-Id"].ToString();
    var timestampHeader = request.Headers["X-Webhook-Timestamp"].ToString();
    var signatureHeader = request.Headers["X-Webhook-Signature"].ToString();

    if (string.IsNullOrEmpty(eventId)
        || !long.TryParse(timestampHeader, NumberStyles.None, CultureInfo.InvariantCulture, out var timestamp)
        || !signatureHeader.StartsWith("sha256=", StringComparison.Ordinal))
    {
        return Results.BadRequest();
    }

    // 3. Validate timestamp tolerance. The recommended tolerance is five minutes.
    var now = DateTimeOffset.UtcNow;
    var signedAt = DateTimeOffset.FromUnixTimeSeconds(timestamp);
    if ((now - signedAt).Duration() > TimeSpan.FromMinutes(5))
    {
        return Results.Unauthorized();
    }

    // 4. Decode the provided signature.
    byte[] provided;
    try
    {
        provided = Convert.FromHexString(signatureHeader.Substring("sha256=".Length));
    }
    catch (FormatException)
    {
        return Results.Unauthorized();
    }

    // 5. Reconstruct the signed message with the exact received bytes.
    var prefix = Encoding.UTF8.GetBytes(timestampHeader + ".");
    var message = new byte[prefix.Length + body.Length];
    Buffer.BlockCopy(prefix, 0, message, 0, prefix.Length);
    Buffer.BlockCopy(body, 0, message, prefix.Length, body.Length);

    // 6. Calculate HMAC-SHA256 and compare in constant time.
    var secret = await secrets.GetSecretAsync(); // Current secret for this endpoint.
    var expected = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), message);
    if (!CryptographicOperations.FixedTimeEquals(provided, expected))
    {
        return Results.Unauthorized();
    }

    // 7. Handle duplicate EventId values for idempotency. The Hub uses at-least-once
    //    delivery, so the same EventId may arrive more than once.
    if (!await idempotency.TryRecordAsync(eventId, now))
    {
        // Already processed: acknowledge so the Hub does not retry.
        return Results.Ok();
    }

    // Process the event.
    return Results.Ok();
});
```

## Replay and duplicate handling

- Reject timestamps outside the configured tolerance. The Hub and receivers should use UTC.
- Reject malformed or non-numeric timestamps and malformed signatures.
- Timestamp validation alone does not prevent replay inside the tolerance window.
- Record processed `EventId` values in a durable idempotency store. Return a 2xx response
  for duplicates so the Hub stops retrying.
- Retention of recorded `EventId` values should at least cover the delivery retry window.

## Secret rotation

Each endpoint has one active signing secret. Rotation generates a new secret and activates
it immediately; the previous secret is not retained by the Hub.

- Copy the new secret from the one-time presentation in the administration UI.
- Update the receiving system before or immediately after rotation.
- Deliveries processed after rotation are signed with the new secret. Queued deliveries
  are signed with the secret current when the worker processes them.
- Receivers that cannot update immediately should accept the previous secret for a short
  controlled transition window, then remove it.
