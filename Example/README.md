# Minimal Publisher Example

This project demonstrates the minimal integration described in Phase 4.

- Defines a business event (`ContactCreatedEvent`).
- Registers it with `ContactCreatedEventRegistration`.
- Injects `IWebhookEventPublisher` only.
- Publishes after the business operation with cancellation token propagation.
- Does not reference Hub repositories, entities, persistence, delivery or security code.

## Registration in an Oqtane module

```csharp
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

## Packaging note

The repository uses a project reference for local development. Published modules should
reference the `StudioElf.WebhookHub.Abstractions` NuGet package. The package contains
contracts only; Webhook Hub must be installed at runtime to provide
`IWebhookEventPublisher`.

See `docs/integration-examples.md` for the full walkthrough.
