# StudioElf.WebhookHub.Abstractions

Independent event publishing abstractions for StudioElf Webhook Hub.

Reference this package from an Oqtane module to publish business events through
`IWebhookEventPublisher` without referencing the Hub implementation, its repositories,
database entities, delivery worker, signing or administration.

## Contents

- `IWebhookEventPublisher`
- `WebhookEventPublishContext`
- `WebhookEventRegistration`

## Runtime requirement

This package provides contracts only. Publishing at runtime requires the StudioElf
Webhook Hub Oqtane module to be installed and running so that an `IWebhookEventPublisher`
implementation is registered in dependency injection. Installing this package does not
install the Webhook Hub runtime.

## Quick start

```csharp
services.AddSingleton(
    new WebhookEventRegistration(
        typeof(ContactCreatedEvent),
        "crm.contact.created",
        schemaVersion: 1,
        displayName: "Contact created",
        description: "Published after a CRM contact is created.",
        publisher: "StudioElf.Module.CRM"));
```

```csharp
public sealed class ContactService
{
    private readonly IWebhookEventPublisher _publisher;

    public ContactService(IWebhookEventPublisher publisher) => _publisher = publisher;

    public Task CreateAsync(int contactId, string email, CancellationToken cancellationToken) =>
        _publisher.PublishAsync(
            new ContactCreatedEvent { ContactId = contactId, Email = email },
            cancellationToken);
}
```

## Compatibility

- Target framework: .NET 11.0
- Versioning: semantic versioning independent of the Hub module database migration version.
- No dependency on Oqtane assemblies, Entity Framework Core or ASP.NET Core hosting.

## Licence

MIT. Repository: https://github.com/leigh-pointer/StudioElf.Module.WebhookHub
