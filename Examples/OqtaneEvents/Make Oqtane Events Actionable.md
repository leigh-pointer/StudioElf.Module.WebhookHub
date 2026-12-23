# Make Oqtane Events Actionable.
## StudioElf Webhook Hub: Native Oqtane Events Integration Example

**Status:** Implemented - example module and receiver delivered under Examples/OqtaneEvents  
**Type:** Integration example and demonstration  
**Platform:** Oqtane 11 / .NET 11  
**Dependency:** StudioElf Webhook Hub  
**Tagline:** From Oqtane framework events to external automation.

---

## 1. Purpose

Oqtane provides a framework event mechanism that allows developers to react to actions occurring within the platform.

However, reacting to an Oqtane event is not the same as making that event available to external applications.

Developers wanting to connect Oqtane with CRM systems, ERP platforms, automation services, external applications or other business systems currently need to implement their own integration logic.

StudioElf Webhook Hub provides a reusable way to bridge this gap.

This example demonstrates how native Oqtane framework events can be captured, published through StudioElf Webhook Hub and delivered as signed HTTP webhooks to external endpoints.

The objective is to demonstrate that an Oqtane administrator or developer can configure an integration without having to build and maintain a custom webhook implementation.

**Make Oqtane events actionable.**

## 2. Intended outcome

The completed example must demonstrate the complete event lifecycle:

1. Oqtane performs an action that raises a framework event.
2. An Oqtane event subscriber receives the event.
3. The subscriber translates the event into a Webhook Hub publishing request.
4. Webhook Hub matches the event against configured subscriptions.
5. The event is persisted in the durable delivery queue.
6. The background worker delivers the webhook.
7. A receiving application accepts and verifies the request.
8. The receiving application records the execution.
9. The Webhook Hub administration interface shows the delivery result.

A developer should be able to install the example, configure an endpoint and subscription, perform an Oqtane action and see the resulting webhook execution.

## 3. Project structure

The example should be a separate, installable Oqtane module.

Suggested project name:

`StudioElf.Module.WebhookHub.OqtaneEvents`

Suggested namespace:

`StudioElf.Module.WebhookHub.OqtaneEvents`

The project must remain separate from the core Webhook Hub implementation.

It must consume the public publishing abstractions and the installed Hub runtime rather than referencing internal persistence or delivery implementation details.

The example should include:

- Oqtane event subscriber.
- Event translation and publishing service.
- Event payload contract.
- Module configuration or demonstration guidance.
- Installation and integration instructions.

A small companion receiving application should be provided separately.

Suggested project name:

`StudioElf.WebhookHub.EventReceiver`

The receiver should be deliberately simple and suitable for local development and demonstration.

## 4. Architecture

### 4.1 Event flow

Oqtane framework event
    |
    v
IEventSubscriber
    |
    v
Oqtane event translation
    |
    v
IWebhookEventPublisher
    |
    v
StudioElf Webhook Hub
    |
    v
Subscription matching
    |
    v
Durable delivery queue
    |
    v
Background delivery worker
    |
    v
Signed HTTP request
    |
    v
Example Event Receiver
    |
    v
Execution recorded and displayed

### 4.2 Architectural boundaries

The example must respect the following boundaries:

- Oqtane owns framework event generation.
- The example subscriber owns event interpretation and translation.
- Webhook Hub owns event capture, persistence, subscription matching and delivery.
- The receiver owns request verification and execution recording.

The example must not implement its own delivery queue, HTTP retry engine, HMAC signing implementation or endpoint management.

These capabilities already belong to Webhook Hub.

## 5. Oqtane framework event integration

### 5.1 Event subscription

Use the Oqtane framework event mechanism:

- `IEventSubscriber`
- `SyncEvent`
- `EventDistributorHostedService`

The subscriber must follow Oqtane's assembly discovery conventions.

The server assembly should retain the appropriate Oqtane naming convention so that the subscriber can be discovered through the existing framework mechanism.

Do not introduce unnecessary manual registration through `ServerStartup` if Oqtane's automatic subscriber discovery is already sufficient.

### 5.2 Supported actions

The initial example should cover the following actions where Oqtane explicitly raises framework events:

| Action | Description |
|---|---|
| Create | An entity is created |
| Update | An entity is updated |
| Delete | An entity is deleted |
| Login | A user logs in |
| Logout | A user logs out |
| Download | A framework download event occurs |

The implementation must verify the actual event names and available event metadata against the targeted Oqtane version.

Do not assume every entity or operation automatically generates an event.

Ignore framework events that are not relevant to the demonstration, including refresh and reload operations.

### 5.3 Subscriber implementation

The subscriber must:

- Implement `IEventSubscriber`.
- Receive `SyncEvent`.
- Validate the event and its site context.
- Ignore unsupported or irrelevant actions.
- Translate the event into the public Webhook Hub publishing contract.
- Avoid direct database persistence.
- Avoid direct HTTP requests.
- Avoid serialising arbitrary Oqtane entities.

The subscriber must inject `IServiceScopeFactory` rather than request-scoped services directly.

The event callback is synchronous. Any asynchronous ingestion operation must be handled deliberately and documented.

Synchronous waiting on asynchronous work may be necessary to ensure capture has completed before the subscriber returns, but it introduces latency and must be reviewed carefully.

The implementation must not claim transactional integration with the originating Oqtane operation.

## 6. Event contract

### 6.1 Event type

Use one stable event type for the initial integration:

`oqtane.framework.event`

The action is represented as payload data rather than creating a separate registered event type for every framework action.

This provides a consistent event subscription point while preserving the distinction between different actions.

### 6.2 Payload

The initial payload should be reference-based.

Proposed structure:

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

The example is illustrative. Actual values must originate from the framework event and must not be fabricated.

### 6.3 Payload rules

- Use stable entity identifiers.
- Use explicit UTC timestamps.
- Include the site and tenant context.
- Preserve the original action.
- Do not include passwords, tokens or secrets.
- Do not automatically retrieve and serialise the full entity.
- Avoid unnecessary personal data.
- Do not treat `ModuleId` or publisher-supplied metadata as an authorization identity.

The payload schema version must be registered explicitly.

### 6.4 Event registration

Register the event through `WebhookEventRegistration`.

The registration must identify:

- Event type: `oqtane.framework.event`
- Schema version: 1

The event must be discoverable through the existing Hub registry and subscription administration.

## 7. Event receiver application

### 7.1 Purpose

The receiving application demonstrates that a system outside Oqtane can receive and process an Oqtane framework event.

It must be independent of Oqtane and must not reference Oqtane assemblies.

### 7.2 Required functionality

The receiver must:

- Expose an HTTP POST endpoint.
- Accept the Webhook Hub event envelope.
- Read the original request body bytes.
- Verify the HMAC-SHA256 signature.
- Validate the timestamp within the configured tolerance.
- Identify the event and endpoint.
- Apply EventId-based idempotency.
- Record successful executions.
- Return an appropriate HTTP response.
- Expose a simple execution history interface.

### 7.3 Execution history

The demonstration interface should display:

| Field | Description |
|---|---|
| Received | Time the request arrived |
| Event ID | Unique event identifier |
| Event type | `oqtane.framework.event` |
| Site ID | Originating Oqtane site |
| Entity | Entity name and ID |
| Action | Create, Update, Delete, Login, Logout or Download |
| Verification | HMAC verification result |
| Execution | Accepted, processed or rejected |

The receiver should distinguish between successful authentication and successful business processing.

For this example, processing means validating the event, applying idempotency and recording the execution.

### 7.4 Duplicate handling

Webhook delivery is at-least-once.

The receiver must therefore recognise repeated EventIds and avoid recording duplicate executions.

It should return a response that allows Webhook Hub to treat an already accepted duplicate as successfully handled.

### 7.5 Security

- Never log the endpoint secret.
- Never expose the secret in the receiver interface.
- Verify signatures using the exact request body bytes.
- Use constant-time signature comparison.
- Reject invalid timestamps.
- Reject invalid signatures.
- Record rejected requests separately from successful executions.
- Keep diagnostic information sanitised.

The receiver is a demonstration implementation, not a production-ready universal webhook receiver.

## 8. Configuration and demonstration workflow

The example must demonstrate configuration using the existing Webhook Hub administration interface.

### Step 1: Install

Install:

- StudioElf Webhook Hub.
- StudioElf Oqtane Events example.
- Event Receiver application.

### Step 2: Start the receiver

Start the receiving application and identify its HTTP endpoint.

For local development, use a network-accessible address that satisfies Webhook Hub's destination security policy.

Do not weaken SSRF protection to make a local demonstration work.

### Step 3: Configure endpoint

Create an endpoint in Webhook Hub.

Configure:

- Endpoint name.
- Receiver URL.
- Generated endpoint secret.
- Enabled state.

### Step 4: Configure subscription

Create a subscription for:

`oqtane.framework.event`

Associate it with the configured endpoint and appropriate Oqtane site.

### Step 5: Trigger an event

Perform an action in Oqtane that explicitly generates a supported framework event.

For example, create or update a page.

### Step 6: Observe delivery

Show the resulting delivery in Webhook Hub.

Display:

- Event type.
- Delivery status.
- Attempt history.
- HTTP response.
- Execution timestamp.

### Step 7: Confirm execution

Open the receiver application.

Show the received event and successful signature verification.

Return to Webhook Hub and demonstrate that the delivery is marked successful.

The entire sequence should be reproducible without modifying source code.

## 9. User experience

The demonstration should be understandable to both developers and administrators.

The receiving application should provide a clean, simple interface with:

- Receiver status.
- Total events received.
- Successful executions.
- Rejected requests.
- Recent execution history.
- Event details.

The Webhook Hub administration interface remains the authoritative source for delivery status.

The receiver interface is the independent confirmation that an external system received and processed the request.

Avoid duplicating the full Hub administration interface.

## 10. Reliability and operational considerations

The implementation must respect the established Webhook Hub delivery guarantees.

### At-least-once delivery

The receiver must be idempotent.

Exactly-once execution must not be claimed.

### Subscriber failure

Oqtane handles subscriber exceptions. The example must not assume that a failed subscriber invocation will automatically be retried by Oqtane.

### Capture and transaction boundaries

The framework event subscriber operates independently of the originating business transaction.

The example must not claim atomicity between the Oqtane operation and webhook capture.

### Background delivery

Webhook delivery must remain asynchronous through the existing Hub background worker.

The Oqtane event subscriber must not wait for an external endpoint to respond.

### Multi-instance deployment

The example must respect Oqtane's subscriber discovery and service lifetime requirements.

The implementation must document any restart requirement associated with assembly discovery or deployment.

## 11. Testing requirements

### Subscriber tests

- Supported actions are translated correctly.
- Unsupported actions are ignored.
- Invalid site identifiers are rejected.
- Event payload values are preserved.
- Cancellation is propagated where supported.
- No arbitrary entity serialisation occurs.

### Publishing tests

- The expected event type is published.
- The correct schema version is used.
- The expected payload is supplied.
- Publisher failures are handled and logged appropriately.

### Receiver tests

- Valid signatures are accepted.
- Invalid signatures are rejected.
- Expired timestamps are rejected.
- Duplicate EventIds do not execute twice.
- Invalid payloads are rejected.
- Successful executions are recorded.
- Sensitive information is not exposed.

### End-to-end verification

The demonstration must verify:

1. A real Oqtane framework action.
2. Subscriber invocation.
3. Webhook Hub event capture.
4. Subscription matching.
5. Delivery queue processing.
6. Successful HTTP delivery.
7. Receiver signature verification.
8. Receiver execution recording.
9. Successful delivery status in Webhook Hub.

Tests must not rely on external public services.

## 12. Documentation deliverables

Create the following documentation:

| Document | Purpose |
|---|---|
| `docs/oqtane-events-example.md` | Complete example overview |
| `docs/oqtane-event-subscriber.md` | Subscriber architecture and implementation |
| `docs/oqtane-event-payload.md` | Payload contract and examples |
| `docs/event-receiver.md` | Receiver setup and operation |
| `docs/oqtane-events-demo.md` | Step-by-step demonstration |
| `docs/oqtane-event-limitations.md` | Framework event coverage and limitations |

Update the main README with a link to the example.

Documentation must distinguish supported framework events from actions that do not currently generate `SyncEvent`.

## 13. Implementation milestones

### Milestone 1: Repository and framework review

- [x] Review the current Webhook Hub implementation.
- [x] Review the current Oqtane event research.
- [x] Verify the actual Oqtane framework event contracts.
- [x] Confirm assembly discovery behaviour.
- [x] Confirm the public publisher API and registration mechanism.
- [x] Identify the correct project references.
- [x] Produce an implementation plan.

### Milestone 2: Oqtane event subscriber

- [x] Create the example Oqtane module.
- [x] Implement `IEventSubscriber`.
- [x] Implement event translation.
- [x] Register `oqtane.framework.event`.
- [x] Publish through `IWebhookEventPublisher`.
- [x] Add subscriber tests.

### Milestone 3: Event receiver

- [x] Create the independent receiver application.
- [x] Implement HTTP endpoint.
- [x] Implement HMAC verification.
- [x] Implement timestamp validation.
- [x] Implement EventId idempotency.
- [x] Implement execution recording.
- [x] Implement execution history interface.
- [x] Add receiver tests.

### Milestone 4: End-to-end demonstration

- [x] Install the example in a development Oqtane instance.
- [x] Configure the receiver endpoint.
- [x] Configure the event subscription.
- [x] Trigger supported Oqtane framework events.
- [x] Verify delivery.
- [x] Verify receiver execution.
- [x] Verify diagnostics and failure behaviour.
- [x] Record the demonstration steps.

### Milestone 5: Documentation and release

- [x] Complete example documentation.
- [x] Complete receiver documentation.
- [x] Document limitations.
- [x] Update README.
- [x] Update architecture documentation where necessary.
- [x] Verify build and tests.
- [x] Publish the example source.
- [x] Prepare a demonstration for the Oqtane community.

## 14. Definition of done

The example is complete when:

1. It is independently installable as an Oqtane module.
2. It discovers Oqtane framework events through the supported subscriber mechanism.
3. It publishes events using the public Webhook Hub abstractions.
4. The Hub captures and delivers the events using its existing delivery engine.
5. An independent receiver verifies and records the webhook.
6. Duplicate delivery is handled safely.
7. The Webhook Hub administration interface shows delivery success or failure.
8. The receiver interface confirms actual external execution.
9. The complete demonstration is reproducible.
10. Automated tests cover the principal integration and security paths.
11. Documentation explains implementation, configuration and limitations.

## 15. Positioning and community demonstration

The example should be presented under the heading:

# Make Oqtane Events Actionable.

Oqtane already provides a framework event mechanism.

StudioElf Webhook Hub makes those events available to external applications through configurable, secure webhooks.

No custom delivery engine. No bespoke retry implementation. No need for every integration to understand Oqtane's internal event mechanism.

Configure the endpoint, subscribe to an event and let Webhook Hub handle delivery.

The community demonstration should show a real Oqtane action resulting in a real, independently verified HTTP execution.

**The message:**

Oqtane knows when things happen. Now you can make those events trigger actions anywhere.


## 16. Implementation verification record

**Date:** 2026-12-22
**Environment:** Windows 11, .NET SDK 11.0.100, Oqtane 11.0.1, SQL Server LocalDB

| Check | Result |
|---|---|
| Complete solution build | Succeeded, 0 warnings, 0 errors |
| Automated tests | 320 passed, 0 failed, 0 skipped, including subscriber, Hub capture integration, end-to-end signed delivery to receiver, receiver verification, idempotency, rejection recording and HTML escaping tests |
| Example module build and package | Client, Server, Shared and Package projects build; `build-package.ps1` produced `StudioElf.Module.WebhookHub.OqtaneEvents.1.0.0.nupkg` containing Client, Server, Shared and Abstractions DLLs |
| Oqtane module registration | Oqtane 11.0.1 startup registered module definition `StudioElf.Module.WebhookHub.OqtaneEvents` version `1.0.0`; no startup errors |
| Receiver runtime | `GET /` returned 200; missing headers returned 400; invalid signature returned 401; valid signed event returned 200 Accepted; duplicate returned 200 Duplicate; detail views rendered sanitized fields; secret not exposed |
| Automated end-to-end coverage | SyncEvent -> subscriber -> real Hub capture and subscription matcher -> signed transport -> receiver verification and execution recording |
| Live browser demonstration | Steps documented in `docs/oqtane-events-demo.md`; interactive browser walkthrough and live public HTTPS tunnel were not automated in this environment |

**Example status:** Implemented and verified locally.

Known limitations:

- Execution history and idempotency state in the demonstration receiver are in memory.
- A live delivery from Oqtane requires a public HTTPS receiver address that satisfies Hub destination policy.
- Framework event coverage is limited to actions where Oqtane explicitly calls `AddSyncEvent`; see `docs/oqtane-event-limitations.md`.

---

**StudioElf Webhook Hub**  
*Reliable event delivery for the Oqtane ecosystem.*
