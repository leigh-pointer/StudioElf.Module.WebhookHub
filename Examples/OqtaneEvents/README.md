# Oqtane Events Example (Example E)

Step-by-step setup for running the native Oqtane framework events example end to end:

```text
Oqtane SyncEvent -> OqtaneEvents module -> Webhook Hub -> signed HTTPS webhook -> Event Receiver
```

For the design background see [Make Oqtane Events Actionable.md](Make%20Oqtane%20Events%20Actionable.md),
[docs/oqtane-events-example.md](../../docs/oqtane-events-example.md) and
[docs/oqtane-event-limitations.md](../../docs/oqtane-event-limitations.md).

## What is in this folder

| Path | Purpose |
|---|---|
| `StudioElf.Module.WebhookHub.OqtaneEvents/` | Installable example Oqtane module. Its `IEventSubscriber` captures supported `SyncEvent` actions and publishes `oqtane.framework.event` through `IWebhookEventPublisher`. |
| `StudioElf.WebhookHub.EventReceiver/` | Independent ASP.NET Core application that verifies HMAC signatures, enforces EventId idempotency, records executions and renders a history dashboard. |
| `Make Oqtane Events Actionable.md` | Specification, design decisions and verification record. |

The example module has no database tables and no migrations. StudioElf Webhook Hub
(`StudioElf.Module.WebhookHub`) must already be installed in the same Oqtane instance
because it provides `IWebhookEventPublisher` and performs delivery.

## Prerequisites

- Windows development machine with PowerShell.
- .NET SDK 11.0.
- Oqtane 11.0.1 source built in Debug at `../oqtane.framework` relative to this
  repository (for example `D:\source\_Oqtane Instances\DevStudio.11\oqtane.framework`).
- StudioElf Webhook Hub module installed and working in that Oqtane instance.
- A tunnel client to expose the local receiver over public HTTPS. The Hub destination
  policy rejects `localhost`, private IP ranges and plain HTTP by default, so a tunnel
  or public HTTPS host is required. Do not weaken `WebhookHub:Security` for the demo.
  Any of Microsoft Dev Tunnels, Cloudflare Tunnel or ngrok works.

If Oqtane lives somewhere else, override `OqtaneFrameworkPath` when building projects
and set `OQTANE_FRAMEWORK_PATH` when building the Hub package Debug deployment.

## 1. Deploy Webhook Hub to the development Oqtane instance

Skip this step if Webhook Hub is already installed in the target Oqtane instance.

In the Oqtane admin UI, the Webhook Hub administration UI is the `WebhookHub` module
itself. Add it to a page (Admin or a private admin page) so administrators can configure
endpoints, subscriptions and deliveries.

To deploy from source into the sibling Oqtane framework build:

1. Stop the Oqtane server (the Debug copy overwrites files in its bin folder).
2. From the repository root, build the Hub Package project in Debug:

   ```powershell
   dotnet build Package/StudioElf.Module.WebhookHub.Package.csproj -c Debug
   ```

   This builds the Hub and copies the Client, Server, Shared and Abstractions assemblies
   into `../oqtane.framework/Oqtane.Server/bin/Debug/net11.0`, and static assets into
   `../oqtane.framework/Oqtane.Server/wwwroot/_content/StudioElf.Module.WebhookHub`.

   If the framework is elsewhere, set the environment variable before building:

   ```powershell
   $env:OQTANE_FRAMEWORK_PATH = "C:\path\to\oqtane.framework"
   dotnet build Package/StudioElf.Module.WebhookHub.Package.csproj -c Debug
   ```

3. Start Oqtane, sign in as an administrator and confirm `WebhookHub` appears under
   **Admin > Module Management**. The first startup applies the Hub migrations.
4. Add the **WebhookHub** module to a page and open it. The page shows the **Endpoints**,
   **Subscriptions** and **Deliveries** sections.

## 2. Deploy the OqtaneEvents example module

Use either the Debug copy (fastest for local development) or the NuGet package.

### Option A: Debug copy into the Oqtane bin folder

1. Stop the Oqtane server.
2. From the repository root:

   ```powershell
   dotnet build Examples/OqtaneEvents/StudioElf.Module.WebhookHub.OqtaneEvents/Package/StudioElf.Module.WebhookHub.OqtaneEvents.Package.csproj -c Debug
   ```

   The Package project builds Shared, Server and Client and runs `debug.cmd`, which
   copies the three `StudioElf.Module.WebhookHub.OqtaneEvents.*.Oqtane.dll` assemblies
   (and PDBs) plus `StudioElf.WebhookHub.Abstractions.dll` into
   `../oqtane.framework/Oqtane.Server/bin/Debug/net11.0`.

   If the framework is elsewhere, pass the path:

   ```powershell
   dotnet build Examples/OqtaneEvents/StudioElf.Module.WebhookHub.OqtaneEvents/Package/StudioElf.Module.WebhookHub.OqtaneEvents.Package.csproj -c Debug -p:OqtaneFrameworkPath="C:\path\to\oqtane.framework"
   ```

3. Start Oqtane. On startup Oqtane loads the module assemblies, registers the
   `OqtaneEvents` module definition and discovers `OqtaneFrameworkEventSubscriber`.
   A process restart is required after deploying or removing the subscriber because
   Oqtane caches subscriber discovery.

You do not have to add the `OqtaneEvents` module to a page for publishing to work. Its
page component is informational only. You can confirm the definition under
**Admin > Module Management**.

### Option B: Build and install the module package

```powershell
pwsh -NoProfile -File Examples/OqtaneEvents/StudioElf.Module.WebhookHub.OqtaneEvents/Package/build-package.ps1
```

This creates:

```text
Examples/OqtaneEvents/StudioElf.Module.WebhookHub.OqtaneEvents/Package/StudioElf.Module.WebhookHub.OqtaneEvents.1.0.0.nupkg
```

In Oqtane, open **Admin > Module Management**, choose **Install Module**, upload the
`.nupkg` and restart Oqtane.

Checkpoint before continuing: Webhook Hub opens without errors and its Subscriptions
event type list includes **Oqtane framework event** (`oqtane.framework.event`). If it
does not, see [Troubleshooting](#troubleshooting).

## 3. Start the Event Receiver and an HTTPS tunnel

The receiver only starts when a secret is configured. You need a placeholder secret
first just to obtain the tunnel URL; you replace it with the real endpoint secret in
step 4.

1. In terminal 1, from the repository root, start the receiver on
   `http://localhost:5088`:

   ```powershell
   $env:WebhookReceiver__Secret = "placeholder"
   dotnet run --project Examples/OqtaneEvents/StudioElf.WebhookHub.EventReceiver/StudioElf.WebhookHub.EventReceiver.csproj
   ```

   Open `http://localhost:5088/`. The dashboard shows **Signing secret: Configured**.

2. In terminal 2, expose local port 5088 over public HTTPS using one of these tools
   (use whichever is installed; open a new terminal after installing a tool so PATH
   refreshes):

   ```powershell
   # Microsoft Dev Tunnels (install once, sign in once, then host)
   winget install --id Microsoft.devtunnel -e
   devtunnel user login
   devtunnel host -p 5088 --allow-anonymous

   # Cloudflare quick tunnel (no account required; install once)
   winget install --id Cloudflare.cloudflared -e
   cloudflared tunnel --url http://localhost:5088

   # ngrok (install once; sign in or configure an auth token)
   winget install --id Ngrok.Ngrok -e
   ngrok http 5088
   ```

   Copy the public HTTPS base URL printed by the tool, for example
   `https://abc123.example-tunnel-host.net`. The receiver webhook URL is that base URL
   plus `/webhooks/studioelf`.

Keep the tunnel running for the rest of the demonstration. If you restart an ephemeral
tunnel and its public URL changes, update the endpoint URL in step 4.

Security notes:

- The tunnel exposes the receiver dashboard and execution detail pages publicly. Use it
  only for the demonstration and stop it when finished.
- Use a placeholder only temporarily. Never commit the real secret or put it in
  `appsettings.json`.
- Every webhook arrived over the tunnel is verified against the real secret from step 4.

## 4. Configure the endpoint and secret in Webhook Hub

1. Open the Webhook Hub page from step 1.
2. In **Endpoints**, choose **Add Endpoint**:
   - **Name**: for example `Local receiver`.
   - **Url**: `https://<tunnel-host>/webhooks/studioelf`.
   - **Timeout**: for example `30` seconds.
   - **Enabled**: checked.
   - Save the endpoint.
3. In the endpoint row, choose **Generate Secret**. The secret is displayed once;
   copy it immediately.
4. Switch to terminal 1, stop the receiver (`Ctrl+C`), then restart it with the real
   secret while keeping the tunnel running:

   ```powershell
   $env:WebhookReceiver__Secret = "<secret copied from Webhook Hub>"
   dotnet run --project Examples/OqtaneEvents/StudioElf.WebhookHub.EventReceiver/StudioElf.WebhookHub.EventReceiver.csproj
   ```

The receiver enforces a five minute timestamp tolerance (`TimestampToleranceSeconds`,
default `300`). Keep the Oqtane host clock and receiver host clock within tolerance.

About the endpoint **Test** button: the Hub diagnostic test sends the reserved event
type `studioelf.webhook.test`. The receiver verifies the signature and accepts the
diagnostic payload, recording `Valid` verification and `Accepted` execution with HTTP
`200`; the Hub reports `Endpoint test succeeded`. A `401` means the receiver secret does
not match the endpoint secret. The test does not create delivery history or a
subscription; the end-to-end check remains an actual framework event in step 6.

## 5. Create the subscription

1. In **Subscriptions**, choose **Add Subscription**:
   - **Endpoint**: the endpoint created in step 4.
   - **Event type**: `oqtane.framework.event` (**Oqtane framework event**, schema
     version 1, publisher `StudioElf.Module.WebhookHub.OqtaneEvents`).
   - **Enabled**: checked.
   - Save the subscription.

Subscriptions are site-scoped. Configure the Hub module in the site where the framework
events occur, or configure a matching subscription in that site.

## 6. Trigger and verify

1. Trigger a supported Oqtane framework action in the same site, for example create or
   update a page, delete a page, or log out and log back in.
2. Open the Webhook Hub **Deliveries** section and choose **Refresh**. The worker polls
   every five seconds by default (`WebhookHub:Delivery:PollIntervalSeconds`). Confirm:
   - Event type: `oqtane.framework.event`
   - Status: `Succeeded`
   - Attempt history shows HTTP `200` and timestamps.
3. Open the receiver dashboard at `http://localhost:5088/` (or the tunnel URL).
   Confirm:
   - **Total received** and **Successful executions** increased.
   - Recent history shows the generated event ID, event type, site ID, entity and
     action (for example `Page` / `Update`).
   - **Verification** is `Valid` and **Execution** is `Accepted`.
   - Clicking the detail link shows the reference payload fields: tenant, site, entity,
     entity ID, action, occurrence time and HTTP status.

Supported actions are `Create`, `Update`, `Delete`, `Login`, `Logout` and `Download`.
`Refresh` and `Reload` are ignored, as are events with no tenant or site context.

## Configuration reference

Receiver settings (`Examples/OqtaneEvents/StudioElf.WebhookHub.EventReceiver/appsettings.json`,
section `WebhookReceiver`, overridable with environment variables):

| Setting | Environment variable | Default | Purpose |
|---|---|---|---|
| `WebhookReceiver:Secret` | `WebhookReceiver__Secret` | empty (startup fails) | Endpoint signing secret. |
| `WebhookReceiver:TimestampToleranceSeconds` | `WebhookReceiver__TimestampToleranceSeconds` | `300` | Allowed timestamp difference. |
| `WebhookReceiver:MaxRecords` | `WebhookReceiver__MaxRecords` | `500` | In-memory history limit. |
| `Urls` | `ASPNETCORE_URLS` | `http://localhost:5088` | Listen address. |

Receiver routes:

- `GET /` - dashboard, metrics and recent executions.
- `GET /executions/{id}` - execution detail.
- `POST /webhooks/studioelf` - signed webhook endpoint.

Hub settings used by the demo: `WebhookHub:Security` (HTTPS required, port 443,
loopback and private addresses rejected), `WebhookHub:Delivery` (worker poll interval
and batch size) and `WebhookHub:Administration` (`ShowEventPayloads`, default `false`).

Example module capture filter (`WebhookHub:OqtaneEvents` in the Oqtane server
configuration or environment variables; process-wide, restart Oqtane after changes):

| Setting | Environment variable | Default | Purpose |
|---|---|---|---|
| `WebhookHub:OqtaneEvents:Enabled` | `WebhookHub__OqtaneEvents__Enabled` | `true` | Master switch for framework event capture. |
| `WebhookHub:OqtaneEvents:Actions` | `WebhookHub__OqtaneEvents__Actions` | all supported actions | Optional allow-list, e.g. `Create,Update,Delete`. |
| `WebhookHub:OqtaneEvents:Entities` | `WebhookHub__OqtaneEvents__Entities` | empty (all) | Optional entity allow-list, e.g. `Page,PageModule`. |

Filtered events are dropped before Hub capture, so they add no synchronous Hub write and
no event store growth. For example, to capture only page and page module changes:

```powershell
$env:WebhookHub__OqtaneEvents__Entities = "Page,PageModule"
```

The same settings can be placed as JSON in Oqtane `appsettings.json` under
`WebhookHub:OqtaneEvents`. Delivery selection remains controlled by Hub subscriptions.

To inspect full event payload JSON in the Deliveries detail row during local development,
start the Oqtane server with the opt-in setting and use an administrator with
`ViewDiagnostics` (or `Edit`):

```powershell
$env:WebhookHub__Administration__ShowEventPayloads = "true"
```

Never enable payload inspection in production; see
[docs/security.md](../../docs/security.md) section 7.

## Troubleshooting

| Symptom | Check |
|---|---|
| `oqtane.framework.event` is missing from the subscription event type list | The example module assemblies are not in the Oqtane bin folder, or Oqtane was not restarted after deployment. Verify `StudioElf.Module.WebhookHub.OqtaneEvents.{Client,Server,Shared}.Oqtane.dll` and `StudioElf.WebhookHub.Abstractions.dll` exist beside `Oqtane.Server.exe`, restart Oqtane and check the Oqtane log for startup errors. |
| No delivery appears after a framework action | Confirm the subscription is enabled for the originating site, the endpoint is enabled, and the action is one of the supported six. Check the Oqtane log for `Oqtane framework event published` or a publish failure entry. Some operations or direct database writes do not raise `SyncEvent`. |
| Delivery failure category `Security` | The endpoint URL is not public HTTPS on port 443, is `localhost`/private, or DNS currently resolves to a prohibited address. Confirm the tunnel is running and copy its current HTTPS URL. Do not disable destination policy. |
| Delivery HTTP `401` or receiver history shows `Invalid signature` | The receiver secret does not match the endpoint secret. Copy the current secret again with **Rotate Secret** and restart the receiver with it. Also check clock skew against the timestamp tolerance. |
| Delivery HTTP `400` or receiver history shows `Rejected` / `Invalid event payload` | The request was signed correctly but the envelope was not a supported framework event or valid diagnostic test payload. Check for a corrupted payload and trigger a real framework event. |
| Receiver returns `Duplicate` | The same EventId was already processed. This is expected for at-least-once retries; no second execution is recorded. Restarting the receiver clears in-memory idempotency state. |
| Receiver exits immediately at startup | `WebhookReceiver__Secret` is not set. Set it in the same PowerShell session before `dotnet run`. |
| Receiver history is empty after restart | History and idempotency state are in memory and clear on restart. |
| Build fails copying files into the Oqtane bin folder | Stop the running Oqtane server before the Debug package build. |
| Tunnel URL stopped working | Ephemeral tunnels issue a new URL when restarted. Update the endpoint URL in Webhook Hub, rerun **Generate Secret** / **Rotate Secret** if needed, and restart the receiver with the matching secret. |
| `devtunnel` is not recognized | Install it with `winget install --id Microsoft.devtunnel -e`, then open a new terminal. Run `devtunnel user login` once before hosting. |

## Run the automated verification

From the repository root:

```powershell
dotnet test Tests/StudioElf.Module.WebhookHub.Tests.csproj
```

`Tests/OqtaneEventsExampleTests.cs` covers subscriber action filtering, payload mapping,
registration metadata, failure isolation, Hub capture and matching integration, the
end-to-end subscriber to receiver flow, receiver signature and timestamp validation,
idempotency, payload rejection and HTML encoding.

## Shut down and clean up

1. Stop the receiver (`Ctrl+C`) and the tunnel.
2. Optionally clear the secret from the PowerShell session:

   ```powershell
   Remove-Item Env:WebhookReceiver__Secret
   ```

3. Optionally remove the `OqtaneEvents` module from **Admin > Module Management**. The
   module owns no database tables, so there is no data to clean up.
4. Leave Webhook Hub installed if you want to keep configuring it; delete the demo
   endpoint and subscription from the Webhook Hub page when no longer needed.
