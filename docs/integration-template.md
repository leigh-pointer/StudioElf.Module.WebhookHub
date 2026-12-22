# Integration Template

A reusable starting point for adding Webhook Hub publishing to an independent Oqtane
module. Copy and adapt; do not copy Hub implementation code.

## Project structure

```text
Your.Module.Crm/
  Server/
    Your.Module.Crm.Server.csproj
    Startup/ServerStartup.cs
    Events/ContactCreatedEvent.cs
    Events/ContactCreatedEventRegistration.cs
    Services/ContactService.cs
  Tests/
    Your.Module.Crm.Tests.csproj
    ContactServiceTests.cs
```

## 1. Server project reference

Reference only the abstractions package:

```xml
<ItemGroup>
  <PackageReference Include="StudioElf.WebhookHub.Abstractions" Version="1.0.0" />
</ItemGroup>
```

For test projects:

```xml
<ItemGroup>
  <PackageReference Include="StudioElf.WebhookHub.Testing" Version="1.0.0" />
</ItemGroup>
```

## 2. Event payload

```csharp
public sealed class ContactCreatedEvent
{
    public int ContactId { get; set; }

    public string Email { get; set; } = string.Empty;
}
```

## 3. Registration descriptor

```csharp
using StudioElf.WebhookHub.Abstractions;

public static class ContactCreatedEventRegistration
{
    public static WebhookEventRegistration Create() =>
        new WebhookEventRegistration(
            typeof(ContactCreatedEvent),
            "crm.contact.created",
            schemaVersion: 1,
            displayName: "Contact created",
            description: "Published after a CRM contact is created.",
            publisher: "Your.Module.Crm");
}
```

## 4. Startup registration

```csharp
using Oqtane.Infrastructure;
using Your.Module.Crm;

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

## 5. Publishing service

```csharp
using StudioElf.WebhookHub.Abstractions;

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
        if (string.IsNullOrWhiteSpace(email))
        {
            throw new ArgumentException("Email is required.", nameof(email));
        }

        // Persist the contact in your module here.

        await _eventPublisher.PublishAsync(
            new ContactCreatedEvent { ContactId = contactId, Email = email },
            cancellationToken);
    }
}
```

Remember: business persistence and Hub capture are not one transaction. Publishing occurs
after the business operation. Handle publishing failures according to your module's
requirements.

## 6. Test

```csharp
var publisher = new RecordingWebhookEventPublisher();
var service = new ContactService(publisher);

await service.CreateContactAsync(1, "contact@example.com");

Assert.Single(publisher.GetEvents<ContactCreatedEvent>());
```

## 7. Deployment checklist

- Reference only `StudioElf.WebhookHub.Abstractions` in publishing code.
- Register event descriptors during server startup.
- Use stable lowercase `{domain}.{entity}.{action}` event names.
- Publish after the business operation succeeds and validate input first.
- Propagate cancellation tokens.
- Add tests using `StudioElf.WebhookHub.Testing`.
- Install Webhook Hub and configure endpoints, secrets and subscriptions.
- Verify HMAC signatures on the receiver using `docs/hmac-verification.md`.
