# StudioElf.WebhookHub.Testing

Optional testing utilities for modules that publish events through StudioElf Webhook Hub.

Reference this package from a test project to verify that a service publishes the expected
events without installing Webhook Hub or running an Oqtane instance.

## Contents

- `RecordingWebhookEventPublisher`: a test implementation of `IWebhookEventPublisher`
  that records published events and supports simulated failures and cancellation.
- `PublishedWebhookEvent`: recorded event data.

The recording publisher provides no persistence or delivery. It is a test double only.

## Example

```csharp
var publisher = new RecordingWebhookEventPublisher();
var service = new ContactService(publisher);

await service.CreateContactAsync(17, "contact@example.com");

var published = Assert.Single(publisher.GetEvents<ContactCreatedEvent>());
Assert.Equal(17, published.ContactId);
```

Simulate a failure or cancellation:

```csharp
publisher.QueueFailure(new InvalidOperationException("Hub unavailable"));
await Assert.ThrowsAsync<InvalidOperationException>(() => service.CreateContactAsync(1, "a@b.com"));

using var cts = new CancellationTokenSource();
cts.Cancel();
await Assert.ThrowsAnyAsync<OperationCanceledException>(
    () => service.CreateContactAsync(1, "a@b.com", cts.Token));
```

## Compatibility

- Target framework: .NET 11.0
- Depends only on `StudioElf.WebhookHub.Abstractions`.
- No Oqtane, Entity Framework Core or ASP.NET Core dependencies.

## Licence

MIT. Repository: https://github.com/leigh-pointer/StudioElf.Module.WebhookHub
