# Developer Getting Started

This guide shows how to publish business events from an Oqtane module to StudioElf
Webhook Hub without referencing Hub internals.

## Prerequisites

- Oqtane 11.0.1 and .NET 11.0.
- StudioElf Webhook Hub module installed in the target Oqtane installation for runtime
  publishing and delivery.
- The `StudioElf.WebhookHub.Abstractions` package (NuGet or local feed).

Referencing the abstractions package supplies contracts only. It does not install the Hub
runtime. An `IWebhookEventPublisher` implementation is registered by an installed Webhook
Hub module. If the Hub is not installed, dependency injection cannot resolve the publisher.

## 1. Install the package

```text
dotnet add PackageReference StudioElf.WebhookHub.Abstractions --version 1.0.0
```

No Oqtane, Entity Framework Core or ASP.NET Core hosting dependency is added to your
module's publishing types.

## 2. Define an event

```csharp
public sealed class ContactCreatedEvent
{
    public int ContactId { get; set; }

    public string Email { get; set; } = string.Empty;
}
```

Use a stable event name in `{domain}.{entity}.{action}` form, for example
`crm.contact.created`. See [event-naming.md](event-naming.md) and
[payload-design.md](payload-design.md).

## 3. Register the event

Register the descriptor during Oqtane module server startup:

```csharp
using Oqtane.Infrastructure;
using StudioElf.Module.Crm;
using StudioElf.WebhookHub.Abstractions;

public class ServerStartup : IServerStartup
{
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton(ContactCreatedEventRegistration.Create());
    }

    public void Configure(IApplicationBuilder app, IWebHostEnvironment env) { }

    public void ConfigureMvc(IMvcBuilder mvcBuilder) { }
}
```

```csharp
public static class ContactCreatedEventRegistration
{
    public static WebhookEventRegistration Create() =>
        new WebhookEventRegistration(
            typeof(ContactCreatedEvent),
            "crm.contact.created",
            schemaVersion: 1,
            displayName: "Contact created",
            description: "Published after a CRM contact is created.",
            publisher: "StudioElf.Module.Crm");
}
```

Registration is explicit. Duplicate payload types or event type names fail deterministically
at startup.

## 4. Publish the event

Inject `IWebhookEventPublisher` and publish after the business operation succeeds:

```csharp
public sealed class ContactService
{
    private readonly IWebhookEventPublisher _eventPublisher;

    public ContactService(IWebhookEventPublisher eventPublisher)
    {
        _eventPublisher = eventPublisher;
    }

    public async Task CreateContactAsync(
        int contactId,
        string email,
        CancellationToken cancellationToken = default)
    {
        // Persist the contact in your module here.

        await _eventPublisher.PublishAsync(
            new ContactCreatedEvent { ContactId = contactId, Email = email },
            cancellationToken);
    }
}
```

To include the originating module id, use the context overload:

```csharp
await _eventPublisher.PublishAsync(
    new ContactCreatedEvent { ContactId = contactId, Email = email },
    new WebhookEventPublishContext { ModuleId = moduleId },
    cancellationToken);
```

The Hub resolves the originating site from the ambient Oqtane context. Publishers never
supply a site id.

Publishing is not transactional with your business operation. If publishing fails, the
business operation is not rolled back. See [integration-examples.md](integration-examples.md).

## 5. Test publishing without the Hub

Add the optional testing package to your test project:

```text
dotnet add PackageReference StudioElf.WebhookHub.Testing --version 1.0.0
```

```csharp
[Fact]
public async Task CreateContact_PublishesEvent()
{
    var publisher = new RecordingWebhookEventPublisher();
    var service = new ContactService(publisher);

    await service.CreateContactAsync(17, "contact@example.com");

    var published = Assert.Single(publisher.GetEvents<ContactCreatedEvent>());
    Assert.Equal(17, published.ContactId);
}
```

See [developer-testing.md](developer-testing.md).

## 6. Install the Hub and configure delivery

1. Install the StudioElf Webhook Hub module in Oqtane.
2. Open the Webhook Hub module administration.
3. Create an endpoint (HTTPS URL, timeout). Generate a signing secret and copy it once.
4. Create a subscription associating the registered event type with the endpoint.
5. Publish a test event from your module.
6. Verify delivery in the Deliveries table and inspect attempts.
7. Use the endpoint Test action to send a signed diagnostic request and confirm the
   receiver's HMAC verification.

## 7. Verify the receiver

Receiving systems verify the signature using the endpoint secret. See
[hmac-verification.md](hmac-verification.md). The example receiver in
`Examples/Receiver` demonstrates signature verification, timestamp tolerance and EventId
idempotency.

## Related documentation

- [event-publishing.md](event-publishing.md)
- [event-naming.md](event-naming.md)
- [payload-design.md](payload-design.md)
- [developer-testing.md](developer-testing.md)
- [integration-examples.md](integration-examples.md)
- [package-reference.md](package-reference.md)
- [hmac-verification.md](hmac-verification.md)
- [security.md](security.md)
- [integration-template.md](integration-template.md)
