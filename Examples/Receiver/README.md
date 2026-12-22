# Receiver Verification Example

This library demonstrates the receiving side of a Webhook Hub integration:

- Verify the HMAC-SHA256 signature against the exact raw request body bytes.
- Validate timestamp tolerance (default five minutes).
- Reject malformed, tampered or stale requests.
- Parse the event envelope and handle duplicate `EventId` values idempotently.

The example is a library, not a running web application. `docs/hmac-verification.md`
contains an ASP.NET Core minimal API version of the same flow.

`InMemoryWebhookIdempotencyStore` is illustrative only. Production receivers must use
durable storage shared by all receiver instances.

The receiver has no dependency on Webhook Hub runtime or Oqtane assemblies.
