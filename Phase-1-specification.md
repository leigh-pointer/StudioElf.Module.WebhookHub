# StudioElf Webhook Hub - Phase 1 Specification

## Foundation and Event Publishing

**Phase:** 1  
**Status:** Complete — baseline recorded 2026-12-04  
**Project:** StudioElf Webhook Hub  
**Repository:** [StudioElf.Module.WebhookHub](https://github.com/leigh-pointer/StudioElf.Module.WebhookHub)

---

## 1. Purpose

Phase 1 establishes the technical foundation of StudioElf Webhook Hub.

The objective is to demonstrate that independently developed Oqtane modules can publish structured business events through a reusable publishing abstraction, with the Hub receiving and persisting those events.

This phase establishes the architectural boundaries and working implementation on which subsequent phases will build.

Phase 1 does not attempt to deliver a complete webhook delivery platform.

## 2. Scope

### Included

- Independent event publishing abstraction.
- Standard event envelope.
- Event type registration.
- Event capture service.
- Oqtane site context association.
- Initial event persistence.
- Example event publisher.
- Automated tests.
- Developer documentation.

### Excluded

The following functionality is explicitly deferred:

- External HTTP webhook delivery.
- Endpoint management.
- Subscription administration.
- HMAC signing.
- Authentication configuration.
- Retry processing.
- Background delivery engine.
- Delivery history UI.
- Inbound webhooks.
- Advanced event filtering.

These capabilities belong to subsequent development phases.

## 3. Technical requirements

### 3.1 Independent publishing abstraction

Introduce an event publishing contract that can be consumed independently of the Hub implementation.

Proposed interface:

```csharp
public interface IWebhookEventPublisher
{
    Task PublishAsync<TEvent>(
        TEvent eventData,
        CancellationToken cancellationToken = default)
        where TEvent : class;
}
```

Requirements:

- The interface must not depend on the Oqtane Hub module.
- Publishers must not need endpoint or delivery configuration.
- The interface must support asynchronous publishing.
- Cancellation must be supported.
- Event payloads must be serialisable.
- The abstraction must remain small and stable.

The final interface and project placement must be validated against the existing Oqtane solution structure before implementation.

The implemented contract retains this method and adds a `WebhookEventPublishContext` overload so a publishing module can supply its `ModuleId`. Site identity remains Hub-resolved and is never supplied by a publisher.

### 3.2 Event envelope

Every published event must be represented by a standard envelope.

| Property | Type | Requirement |
|---|---|---|
| EventId | Guid | Unique event identifier |
| EventType | string | Registered event type |
| OccurredUtc | DateTime | UTC occurrence timestamp |
| SiteId | int | Originating Oqtane site |
| ModuleId | int? | Originating module, where applicable |
| SchemaVersion | int | Payload schema version |
| Payload | JSON representation | Event-specific data |

Requirements:

- Event identity must be unique.
- Event timestamps must be UTC.
- Site context must be retained.
- Payloads must not contain framework-specific database entities.
- Event type identifiers must be stable.
- Schema version must be explicit.

### 3.3 Event registration

Introduce a registry that identifies supported event types.

Proposed interface:

```csharp
public interface IWebhookEventRegistry
{
    void Register<TEvent>(string eventType)
        where TEvent : class;

    IReadOnlyCollection<string> GetRegisteredEvents();
}
```

Requirements:

- Event types must be registered explicitly.
- Duplicate event type registrations must be handled deterministically.
- Event type names must be stable and documented.
- The registry must not become a dependency of individual business event classes.
- Registration and discovery must be testable.

### 3.4 Event capture

Implement the Hub-side service responsible for receiving published events.

Requirements:

- Receive events through the publishing contract implementation.
- Construct or validate the event envelope.
- Associate the originating Oqtane site.
- Validate the event type.
- Serialise the event payload.
- Persist the event.
- Return an appropriate result to the publisher.

Persistence must be asynchronous and honour the publisher's cancellation token.

Event capture must not initiate external HTTP delivery.

### 3.5 Persistence

Introduce the initial persistence model for captured events.

The persistence implementation must:

- Follow established Oqtane repository and entity conventions.
- Retain event identity and type.
- Retain originating site context.
- Retain event timestamps.
- Store the serialised payload.
- Support retrieval for verification and future processing.
- Enforce site-level data isolation.

In-memory collections or static dictionaries must not be used as authoritative storage.

The Phase 1 persistence model should be designed so that Phase 2 can introduce delivery state and outbox processing without unnecessarily replacing the initial event representation.

### 3.6 Example publisher

Provide a simple example demonstrating how an independently developed Oqtane module publishes an event.

Example event:

```csharp
public sealed class ContactCreatedEvent
{
    public int ContactId { get; set; }

    public string Email { get; set; } = string.Empty;
}
```

Example publishing operation:

```csharp
await eventPublisher.PublishAsync(
    new ContactCreatedEvent
    {
        ContactId = contactId,
        Email = contactEmail
    },
    cancellationToken);
```

The example must demonstrate that the publishing module only depends on the abstraction.

It must not reference the Hub's internal services, repositories or persistence implementation.

Phase 1 provides the example as an illustrative class library (`StudioElf.Module.WebhookHubExample`), not as a complete, installable Oqtane module. It demonstrates the publishing contract and the event registration pattern. Publishing at runtime requires the Webhook Hub module to be installed and an `IWebhookEventPublisher` implementation registered; referencing the abstractions package alone supplies contracts only, not a runtime implementation.

## 4. Oqtane integration requirements

The implementation must respect the existing Oqtane module architecture.

Requirements:

- Follow the existing Client, Server and Shared project conventions.
- Follow the established module lifecycle and service registration.
- Use Oqtane site context appropriately.
- Respect permissions and server-side validation.
- Use established persistence conventions.
- Use `ILogManager` for platform-aligned logging.
- Avoid introducing unnecessary JavaScript.
- Avoid introducing unrelated third-party dependencies.

Existing Oqtane event infrastructure must be investigated before implementing framework-event integration.

In particular, determine how existing event subscription and distribution capabilities can be reused.

Phase 1 does not require automatic subscription to every Oqtane framework event.

## 5. Testing requirements

Automated tests must cover the core publishing and capture behaviour.

Minimum test coverage:

1. Valid event registration.
2. Duplicate event registration handling.
3. Event envelope creation.
4. Unique event identity.
5. UTC timestamp handling.
6. Event payload serialisation.
7. Successful event publishing.
8. Event persistence.
9. Site context association.
10. Invalid event handling.
11. Cancellation behaviour.
12. Independent publishing abstraction usage.

Tests should verify observable behaviour rather than simply asserting that implementation methods were called.

Where practical, persistence and site isolation should also have integration-level tests.

## 6. Documentation requirements

Phase 1 documentation must explain:

- Project architecture.
- Publishing abstraction.
- Event envelope structure.
- Event registration.
- Example publisher integration.
- Current implementation status.
- Known limitations.
- Subsequent development phases.

The README must distinguish implemented functionality from planned functionality.

## 7. Definition of done

Phase 1 is considered complete when:

- The solution builds successfully.
- The publishing abstraction is implemented and independent of Hub internals.
- The event envelope is implemented.
- The event registry is implemented.
- The Hub can receive and persist a published event.
- Site context is correctly associated.
- The example publisher demonstrates independent integration.
- Automated tests cover the core functionality.
- Documentation reflects the actual implementation.
- No secrets, credentials or customer data are committed.
- Changes are committed and pushed to the public GitHub repository.

---

## 8. Phase 1 implementation checklist

Use this checklist to track actual implementation progress.

### A. Repository and solution

- [x] Review existing repository structure.
- [x] Confirm Oqtane template conventions.
- [x] Confirm target .NET and Oqtane versions.
- [x] Review existing dependency injection and service registration.
- [x] Confirm project and namespace naming.
- [x] Establish the test project structure.
- [x] Confirm MIT licence and repository documentation.

### B. Event publishing abstraction

- [x] Define `IWebhookEventPublisher`.
- [x] Define publishing method and cancellation behaviour.
- [x] Establish abstraction project placement.
- [x] Ensure no dependency on Hub internals.
- [x] Add unit tests for the publishing contract.

### C. Event envelope

- [x] Implement event envelope.
- [x] Implement unique event identity.
- [x] Implement event type identification.
- [x] Implement UTC occurrence timestamp.
- [x] Implement site and module context.
- [x] Implement schema version.
- [x] Implement payload serialisation.
- [x] Add envelope tests.

### D. Event registry

- [x] Define `IWebhookEventRegistry`.
- [x] Implement event registration.
- [x] Implement event discovery.
- [x] Handle duplicate registrations.
- [x] Add registry tests.

### E. Event capture and persistence

- [x] Implement Hub-side publishing service.
- [x] Validate registered event types.
- [x] Capture originating site context.
- [x] Implement event serialisation.
- [x] Implement persistence entity.
- [x] Implement repository and data access.
- [x] Verify site-level isolation.
- [x] Add persistence tests.

### F. Example publisher

- [x] Define example business event.
- [x] Demonstrate publishing through the abstraction.
- [x] Verify no dependency on Hub internals.
- [x] Document the integration process.

### G. Verification and quality

- [x] Build the complete solution.
- [x] Run automated tests.
- [x] Verify event persistence.
- [x] Verify site isolation.
- [x] Verify cancellation handling.
- [x] Review error handling.
- [x] Review logging.
- [x] Review security boundaries.
- [x] Confirm no unnecessary dependencies.
- [x] Confirm no secrets or customer data are committed.

### H. GitHub delivery

- [x] Update README with actual implementation status.
- [x] Commit Phase 1 specification.
- [x] Commit architecture documentation.
- [x] Commit roadmap documentation.
- [x] Commit implementation.
- [x] Push changes to GitHub.
- [x] Review the public repository.
- [x] Create a Phase 1 development milestone or release when appropriate.

---

## 9. Engineering constraints

All implementation work must follow these principles:

1. Do not introduce functionality outside Phase 1 without an explicit architectural reason.
2. Do not couple publishers to the Hub implementation.
3. Do not introduce in-memory authoritative event storage.
4. Do not bypass Oqtane permissions or site context.
5. Do not assume successful compilation proves correctness.
6. Do not accept AI-generated code without reviewing its assumptions and behaviour.
7. Preserve existing Oqtane conventions and public APIs.
8. Keep implementation changes focused and testable.

## 10. Phase 1 completion outcome

At the end of Phase 1, StudioElf Webhook Hub will have a working event publishing and capture foundation.

Independent Oqtane modules will be able to publish structured events through a reusable contract, and the Hub will be able to receive and persist those events.

This establishes the foundation for Phase 2: reliable asynchronous webhook delivery.

## 11. Phase 1 verification record

**Date:** 2026-12-04  
**Environment:** Windows 11, .NET SDK 11.0.100, Oqtane 11.0.0

| Check | Result |
|---|---|
| `dotnet build StudioElf.Module.WebhookHub.slnx` | Succeeded, 0 warnings, 0 errors |
| `dotnet test Tests/StudioElf.Module.WebhookHub.Tests.csproj` | 37 passed, 0 failed |
| Migrations | `01000000_InitializeModule` baseline and `01000001_AddEventTable`; `ReleaseVersions = 1.0.0,1.0.0.1` |
| Automated build and test workflow | `.github/workflows/build.yml` builds Oqtane `v11.0.0`, the solution and the tests |

Phase 1 status: complete.

---

**StudioElf Webhook Hub**

*Reliable event delivery for the Oqtane ecosystem.*