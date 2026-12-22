# Testing Publisher Integrations

Module developers can test event-publishing services without installing Webhook Hub or
running an Oqtane instance.

## Install the testing package

```text
dotnet add PackageReference StudioElf.WebhookHub.Testing --version 1.0.0
```

The package depends only on `StudioElf.WebhookHub.Abstractions`. It contains no Hub
implementation and no Oqtane dependency.

## RecordingWebhookEventPublisher

`RecordingWebhookEventPublisher` implements `IWebhookEventPublisher` for tests:

| Member | Purpose |
|---|---|
| `PublishedEvents` | Snapshot of all recorded events in publish order |
| `Count` | Number of recorded events |
| `GetEvents<TEvent>()` | Recorded payloads of a specific type |
| `GetLast<TEvent>()` | Most recent payload of a specific type |
| `QueueFailure(Exception)` | Next publish call throws the exception; not recorded |
| `NextFailure` | One-shot failure exception |
| `Clear()` | Removes recorded events and queued failures |

It performs no persistence and no delivery.

## Example tests

```csharp
using StudioElf.Module.Helpdesk;
using StudioElf.WebhookHub.Testing;

public class HelpdeskTicketServiceTests
{
    [Fact]
    public async Task CreateTicket_PublishesExpectedEvent()
    {
        var publisher = new RecordingWebhookEventPublisher();
        var service = new HelpdeskTicketService(publisher, moduleId: 17);

        await service.CreateTicketAsync(100, "Printer offline");

        var published = Assert.Single(publisher.GetEvents<TicketCreatedEvent>());
        Assert.Equal(100, published.TicketId);
        Assert.Equal("Printer offline", published.Subject);
        Assert.Equal(17, Assert.Single(publisher.PublishedEvents).ModuleId);
    }

    [Fact]
    public async Task CreateTicket_InvalidInput_DoesNotPublish()
    {
        var publisher = new RecordingWebhookEventPublisher();
        var service = new HelpdeskTicketService(publisher);

        await Assert.ThrowsAsync<ArgumentException>(() => service.CreateTicketAsync(1, " "));

        Assert.Equal(0, publisher.Count);
    }

    [Fact]
    public async Task PublishFailure_Propagates()
    {
        var publisher = new RecordingWebhookEventPublisher();
        publisher.QueueFailure(new InvalidOperationException("Hub unavailable"));
        var service = new HelpdeskTicketService(publisher);

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.CreateTicketAsync(2, "Subject"));
    }

    [Fact]
    public async Task CancelledToken_DoesNotPublish()
    {
        var publisher = new RecordingWebhookEventPublisher();
        var service = new HelpdeskTicketService(publisher);
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => service.CreateTicketAsync(3, "Subject", cts.Token));

        Assert.Equal(0, publisher.Count);
    }
}
```

## Testing registration descriptors

Descriptors are plain objects and can be asserted directly:

```csharp
var registration =  ContactCreatedEventRegistration.Create();
Assert.Equal("contact.created", registration.EventType);
Assert.Equal(1, registration.SchemaVersion);
Assert.Equal("Contact created", registration.DisplayName);
```

## Testing multiple event types

Register multiple descriptors as in `HelpdeskEventRegistrations.CreateAll()` and assert
each `WebhookEventRegistration` has the expected event type, schema version and metadata.

## Notes

- Cancellation tokens are recorded on each `PublishedWebhookEvent` and pre-cancelled tokens
  throw `OperationCanceledException` without recording.
- The test publisher does not validate event registration. Registration validation belongs
  to the Hub's registry and is tested in the Hub test suite.
- No mocking framework is required.
