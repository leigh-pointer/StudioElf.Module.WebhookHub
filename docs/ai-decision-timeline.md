# AI Decision Timeline

## Purpose

This document captures **non-trivial AI-assisted decisions** so that:

- Mistakes are not rediscovered
- Framework invariants remain visible
- AI tools are guided by historical context

This is not a chat log.
This is a **governance artifact**.

---

## When to Add an Entry

Add an entry when:

- AI produced plausible but incorrect output
- A framework invariant was rediscovered
- A fix required multiple AI iterations
- The outcome should influence future AI behavior
- A refusal based on architectural or framework constraints
- A correction after multiple iterations
- Identification of an incorrect assumption

The AI MUST:

1. Propose a new entry for `docs/ai-decision-timeline.md`
2. Ask for confirmation before writing
3. Use the canonical entry format

Failure to do so is a governance violation.

Do NOT add entries for trivial fixes.

---

## Entry Format

### YYYY-MM-DD - Short Description

**Context**  
What was being built or fixed.

**Observed Failure**  
What went wrong (symptoms).

**Incorrect Assumption**  
What assumption (human or AI) proved false.

**Root Cause**  
The actual invariant or rule that was violated.

**Correct Pattern**  
The canonical approach that resolved the issue.

**Enforcement Update**  
What rule, instruction, or prompt was updated to prevent recurrence.

---

### 2026-12-04 - Module targeted net10.0 against Oqtane 11 framework

**Context**
Starting Phase 1 implementation on the template-generated StudioElf.Module.WebhookHub solution.

**Observed Failure**
`dotnet build` failed with `CS1705` in the Shared project: `Oqtane.Shared` Version 11.0.0.0 uses `System.Runtime` 11.0.0.0, but the project referenced `System.Runtime` 10.0.0.0.

**Incorrect Assumption**
The template's `net10.0` target framework matched the locally built Oqtane framework.

**Root Cause**
The framework is Oqtane 11.0.0 and builds `net11.0`. The module was scaffolded for .NET 10. Direct `<Reference>` HintPaths bypassed package compatibility checks, so the mismatch surfaced only at compile time.

**Correct Pattern**
Verify `Oqtane.Shared.Constants.Version` and `Directory.Build.props` before building. Align all module `TargetFramework` values and `Microsoft.*` package versions with the framework (net11.0 / 11.0.0).

**Enforcement Update**
Runtime awareness step: confirm the Oqtane version and target framework before generation. Module projects in this repository target `net11.0`.

---

### 2026-12-04 - Event registration decoupled through DI descriptors

**Context**
Designing Phase 1 event registration while requiring publishing modules to reference only the abstractions assembly.

**Observed Failure**
A direct `IWebhookEventRegistry` dependency would force every publishing module to reference the Hub implementation. Having the Hub reference each publisher would invert the dependency instead.

**Incorrect Assumption**
Publishers could call the Hub registry directly, or the Hub could reference known publisher assemblies at startup.

**Root Cause**
Both directions couple publisher and Hub. The publishing independence boundary requires a shared contract that neither side implements for the other.

**Correct Pattern**
`WebhookEventRegistration` is defined in `StudioElf.WebhookHub.Abstractions`. A module's `IServerStartup` adds a descriptor to the service collection. The Hub registry singleton consumes `IEnumerable<WebhookEventRegistration>` at startup. Duplicate payload types or event type names throw deterministically.

**Enforcement Update**
Documented in `docs/event-publishing.md`. Future event types register through descriptors rather than Hub references.

---

### 2026-12-04 - SQLite lost DateTimeKind on persisted UTC timestamps

**Context**
Writing Phase 1 EF Core persistence integration tests for `WebhookEvent.OccurredUtc` against SQLite.

**Observed Failure**
The value round-tripped correctly but materialised with `DateTimeKind.Unspecified`, failing the UTC assertion.

**Incorrect Assumption**
Storing a UTC `DateTime` preserves its `DateTimeKind` across relational providers.

**Root Cause**
Most relational providers, including SQLite and SQL Server, do not persist `DateTimeKind`. UTC values are stored, but EF Core cannot infer the kind when reading them back.

**Correct Pattern**
Apply an EF Core value converter that re-specifies `DateTimeKind.Utc` on read. Write values from `DateTime.UtcNow` or `TimeProvider.GetUtcNow()`.

**Enforcement Update**
`WebhookHubContext` applies the converter, and the integration test asserts `Kind == Utc`. Review future persisted `DateTime` properties for the same loss.

---

### 2026-12-04 - Asynchronous publishing contract used synchronous persistence

**Context**
Phase 1 close-out review of the event publishing implementation.

**Observed Failure**
`IWebhookEventPublisher.PublishAsync` returned a completed task after synchronous repository persistence. The database write could not be cancelled, and the method was not genuinely asynchronous.

**Incorrect Assumption**
Returning `Task` from the capture service satisfied the asynchronous contract even when the underlying persistence was synchronous.

**Root Cause**
The repository exposed `AddEvent` using synchronous `SaveChanges`; the publisher's `Task` signature hid a blocking database operation.

**Correct Pattern**
Persistence is asynchronous end to end: `AddEventAsync` awaits `SaveChangesAsync(cancellationToken)`, and the capture service awaits it with the publisher's cancellation token. Tests cover cancellation through the persistence path.

**Enforcement Update**
`IWebhookEventRepository` is async-only. Reviews verify that asynchronous contracts do not wrap synchronous I/O.

---

### 2026-12-04 - Oqtane system events are SyncEvent only

**Context**
Assessing whether StudioElf Webhook Hub can intercept Oqtane "system events" and forward them as webhooks.

**Observed Failure**
The initial framing assumed Oqtane exposed a catalogue of system events. Source review found no `SystemEvent`, event bus, domain-event or webhook abstraction.

**Incorrect Assumption**
Oqtane has a general system-event mechanism with rich payloads.

**Root Cause**
The only event mechanism is `SyncManager.EntityChanged` delivered to `IEventSubscriber` implementations. It is synchronous and in-process, carries a thin `SyncEvent` (entity name/id, action, tenant/site), is raised only by explicit `AddSyncEvent` calls, and does not store Create/Update/Delete events.

**Correct Pattern**
A Hub `IEventSubscriber` in the `*.Server.Oqtane` assembly is auto-discovered. Capture `Create`, `Update`, `Delete`, `Login`, `Logout` and `Download`; ignore `Refresh` and `Reload` and events without a valid site. Persist a reference-only `oqtane.entity.changed` event immediately, and deliver later through the existing durable delivery pipeline. Never perform external HTTP delivery inside the handler.

**Enforcement Update**
Recorded in `docs/oqtane-framework-events.md`. Phase 2 roadmap includes the capture bridge. No runtime code was added in this change.

---

## Current Status

_5 decisions recorded._

Entries are binding context, not instructions. Apply the correct pattern in future work.
