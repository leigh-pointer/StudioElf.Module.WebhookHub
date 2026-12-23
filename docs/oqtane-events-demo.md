# Oqtane Events Demonstration

Step-by-step demonstration of native Oqtane framework events delivered as signed webhooks.

Setup walkthrough: [Examples/OqtaneEvents/README.md](../Examples/OqtaneEvents/README.md).

## 1. Install components

- Install StudioElf Webhook Hub in Oqtane.
- Install the example module package
  `StudioElf.Module.WebhookHub.OqtaneEvents.1.0.0.nupkg` through Oqtane module management,
  or build the Package project in Debug so the assemblies are copied into the development
  Oqtane server bin and restart Oqtane.
- Restart Oqtane after deploying the example module so Oqtane discovers
  `OqtaneFrameworkEventSubscriber` and the Hub registry loads `oqtane.framework.event`.

The example module has no database tables or migrations.

## 2. Start the receiver

Configure the receiver with the endpoint secret once it has been generated in step 3.
For initial startup the secret can be a placeholder; restart after setting the real one.

```powershell
$env:WebhookReceiver__Secret = "<endpoint secret>"
dotnet run --project Examples/OqtaneEvents/StudioElf.WebhookHub.EventReceiver/StudioElf.WebhookHub.EventReceiver.csproj
```

Expose the receiver at a public HTTPS address (for example a tunnel or public host). Hub
destination policy rejects localhost and private network addresses by default. Do not
weaken destination security.

## 3. Configure the endpoint

In Webhook Hub administration:

1. Add an endpoint with the public HTTPS receiver URL
   (`https://<public-host>/webhooks/studioelf`), timeout and enabled state.
2. Use **Generate secret** and copy the one-time secret into the receiver configuration,
   then restart the receiver.
3. Use **Test** to send a signed `studioelf.webhook.test` diagnostic request. The receiver
   verifies the signature and accepts the diagnostic payload, recording `Valid`
   verification and `Accepted` execution with HTTP `200`; the Hub test reports success.
   A `401` (`Invalid signature`) indicates the receiver secret does not match the endpoint
   secret. The test does not create delivery history.

## 4. Configure the subscription

1. Add a subscription for event type `oqtane.framework.event` (schema version 1).
2. Associate it with the endpoint and ensure it is enabled for the originating site.

## 5. Trigger a framework event

Perform an Oqtane action that explicitly raises a supported `SyncEvent`, for example create
or update a page, or log in or out.

Supported actions: `Create`, `Update`, `Delete`, `Login`, `Logout`, `Download`.

## 6. Observe Webhook Hub delivery

Open the Webhook Hub Deliveries view and confirm:

- Event type `oqtane.framework.event`.
- Status `Succeeded` (or `RetryScheduled`/`Failed` with failure category and attempts).
- Attempt history, HTTP status and timestamps.

## 7. Confirm external execution

Open the receiver at `/` and confirm:

- Total received and successful executions increased.
- Recent history shows the event ID, entity, action and site.
- Verification is `Valid` and execution is `Accepted`.
- Detail view shows the reference payload fields.

The receiver history is the independent confirmation that an external system received and
processed the request.

## Failure checks

- Use a wrong secret in the receiver: requests are rejected `401`, Hub records `HttpStatus`
  failure and retries according to retry policy. Rejected requests appear in receiver
  history with `Invalid signature` and `Rejected`.
- Use an invalid IP/loopback URL: endpoint policy rejects configuration; a changed DNS
  result at delivery time is rejected by the worker with `Security` category.
- Send the same event twice: the receiver returns `Duplicate` and does not record a second
  execution.

## Reproducibility

Configuration is performed through the existing Hub administration interface. No source
changes are required for the demonstration.
