# Event Receiver Application

`StudioElf.WebhookHub.EventReceiver` is a small independent ASP.NET Core application that
demonstrates receiving, verifying and recording Oqtane framework events delivered by
StudioElf Webhook Hub.

Location: `Examples/OqtaneEvents/StudioElf.WebhookHub.EventReceiver/`

It references no Oqtane assemblies. It reuses the signature verifier and idempotency
contract from `Examples/Receiver`.

## Configuration

`appsettings.json` contains a `WebhookReceiver` section:

| Key | Default | Purpose |
|---|---|---|
| `Secret` | empty | Endpoint signing secret. Must be provided at runtime. |
| `TimestampToleranceSeconds` | `300` | Allowed clock difference for `X-Webhook-Timestamp`. |
| `MaxRecords` | `500` | Maximum in-memory execution records retained. |
| `Urls` | `http://localhost:5088` | Default listen address. |

Provide the secret through environment variables or user secrets; never commit it:

```powershell
$env:WebhookReceiver__Secret = "<endpoint secret copied once from Webhook Hub>"
dotnet run --project Examples/OqtaneEvents/StudioElf.WebhookHub.EventReceiver/StudioElf.WebhookHub.EventReceiver.csproj
```

The application fails at startup when `Secret` is missing.

## Receiving endpoint

`POST /webhooks/studioelf`

- Reads the exact raw request body bytes.
- Verifies `X-Webhook-Timestamp` and `X-Webhook-Signature` using HMAC-SHA256 over
  `<timestamp>.<body bytes>` with constant-time comparison.
- Rejects malformed or missing headers with `400`.
- Rejects expired timestamps and invalid signatures with `401`.
- Accepts `eventType` `oqtane.framework.event` with valid reference payload fields.
- Accepts the Hub diagnostic test event `studioelf.webhook.test` when the signed payload
  contains `"test": true`, recording it as `Valid` verification and `Accepted` execution
  with the message `Diagnostic test event accepted and recorded.` This lets the Hub
  endpoint **Test** action verify connectivity and signing.
- Rejects other event types or invalid payloads with `400` after signature verification.
- Applies EventId idempotency. A duplicate returns `200` with status `Duplicate` so the
  Hub stops retrying; duplicate executions are not recorded.
- Returns `200` with status `Accepted` for a newly executed event.
- Records rejected requests separately from successful executions.
- Never logs or returns the secret, signature, headers or raw body.

## Interface

- `GET /` shows receiver status, signing secret state (Configured or Not configured),
  timestamp tolerance and metrics: total received, successful executions, rejected
  requests and duplicates. It lists recent execution history with links to detail.
- `GET /executions/{id}` shows event identity, event type, tenant and site, entity,
  action, occurrence time, verification result, execution result, HTTP status and
  sanitised message.

Verification and execution are separate fields. A request can be cryptographically valid
yet rejected as an invalid payload. Rejected requests are recorded with verification and
execution statuses.

All displayed values are HTML-encoded.

## HTTPS and destination security

Webhook Hub requires HTTPS and rejects loopback, private and link-local destinations by
default. A receiver on `http://localhost:5088` cannot be called directly by the Hub.

For a local demonstration, expose the receiver through a public HTTPS address or tunnel
that resolves to a public IP, and run the receiver behind it. Do not weaken SSRF policy or
allowed IP ranges to make a local URL work. See [oqtane-events-demo.md](oqtane-events-demo.md).

## Limitations

- Execution history and idempotency state are in memory and are cleared on restart. This
  is a demonstration receiver, not a production webhook endpoint.
- Production receivers need durable execution and idempotency storage, deployment behind
  HTTPS, and their own access controls.
