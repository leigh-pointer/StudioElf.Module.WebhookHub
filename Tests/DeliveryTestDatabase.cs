using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;
using StudioElf.Module.WebhookHub.Enums;
using StudioElf.Module.WebhookHub.Repository;
using WebhookDeliveryEntity = StudioElf.Module.WebhookHub.Models.WebhookDelivery;
using WebhookEndpointEntity = StudioElf.Module.WebhookHub.Models.WebhookEndpoint;
using WebhookEventEntity = StudioElf.Module.WebhookHub.Models.WebhookEvent;
using WebhookSubscriptionEntity = StudioElf.Module.WebhookHub.Models.WebhookSubscription;

namespace StudioElf.Module.WebhookHub.Tests;

internal static class TestSigningSecret
{
    public const string Secret = "test-signing-secret";
    public const string Protected = FakeSecretProtector.Prefix + Secret;
}

internal sealed class DeliveryTestDatabase : IDisposable
{
    public DeliveryTestDatabase(DateTimeOffset? startUtc = null)
    {
        DatabasePath = Path.Combine(Path.GetTempPath(), $"studioelf-webhookhub-engine-{Guid.NewGuid():N}.db");
        TimeProvider = new MutableTimeProvider(startUtc ?? new DateTimeOffset(2026, 12, 22, 12, 0, 0, TimeSpan.Zero));

        var factory = new TestDbContextFactory(new TestDbContextDependencies(), DatabasePath);
        using (var db = factory.CreateDbContext())
        {
            db.Database.EnsureCreated();
        }

        Deliveries = new WebhookDeliveryRepository(factory, TimeProvider);
        Events = new WebhookEventRepository(factory);
        Endpoints = new WebhookEndpointRepository(factory);
        Subscriptions = new WebhookSubscriptionRepository(factory);
        Attempts = new WebhookDeliveryAttemptRepository(factory);
    }

    public string DatabasePath { get; }

    public MutableTimeProvider TimeProvider { get; }

    public WebhookDeliveryRepository Deliveries { get; }

    public WebhookEventRepository Events { get; }

    public WebhookEndpointRepository Endpoints { get; }

    public WebhookSubscriptionRepository Subscriptions { get; }

    public WebhookDeliveryAttemptRepository Attempts { get; }

    public async Task<WebhookEventEntity> SeedEventAsync(
        int siteId = 1,
        string eventType = "contact.created",
        string payload = "{\"contactId\":7,\"email\":\"person@example.com\"}",
        int? moduleId = 3)
    {
        return await Events.AddEventAsync(new WebhookEventEntity
        {
            EventId = Guid.NewGuid(),
            EventType = eventType,
            OccurredUtc = TimeProvider.GetUtcNow().UtcDateTime,
            SiteId = siteId,
            ModuleId = moduleId,
            SchemaVersion = 2,
            Payload = payload
        });
    }

    public async Task<WebhookEndpointEntity> SeedEndpointAsync(
        int siteId = 1,
        string url = "https://example.com/hook",
        int timeoutSeconds = 30,
        bool isEnabled = true,
        bool withSecret = true)
    {
        return await Endpoints.AddEndpointAsync(new WebhookEndpointEntity
        {
            SiteId = siteId,
            Name = "Test Endpoint",
            Url = url,
            IsEnabled = isEnabled,
            TimeoutSeconds = timeoutSeconds,
            ProtectedSecret = withSecret ? TestSigningSecret.Protected : null
        });
    }

    public async Task<WebhookSubscriptionEntity> SeedSubscriptionAsync(
        int siteId,
        int endpointId,
        string eventType = "contact.created",
        bool isEnabled = true)
    {
        return await Subscriptions.AddSubscriptionAsync(new WebhookSubscriptionEntity
        {
            SiteId = siteId,
            WebhookEndpointId = endpointId,
            EventType = eventType,
            IsEnabled = isEnabled
        });
    }

    public async Task<WebhookDeliveryEntity> SeedDeliveryAsync(
        int siteId = 1,
        Guid? eventId = null,
        int subscriptionId = 1,
        string destinationUrl = "https://example.com/hook",
        WebhookDeliveryStatus status = WebhookDeliveryStatus.Pending,
        DateTime? nextAttemptUtc = null,
        DateTime? leaseUntilUtc = null,
        Guid? leaseId = null,
        int attemptCount = 0,
        string? lastError = null,
        string? lastFailureCategory = null)
    {
        return await Deliveries.AddDeliveryAsync(new WebhookDeliveryEntity
        {
            SiteId = siteId,
            EventId = eventId ?? Guid.NewGuid(),
            WebhookSubscriptionId = subscriptionId,
            DestinationUrl = destinationUrl,
            Status = status,
            AttemptCount = attemptCount,
            LastError = lastError,
            LastFailureCategory = lastFailureCategory,
            NextAttemptUtc = nextAttemptUtc ?? TimeProvider.GetUtcNow().UtcDateTime.AddSeconds(-1),
            LeaseUntilUtc = leaseUntilUtc,
            LeaseId = leaseId
        });
    }

    public async Task<(WebhookEventEntity Event, WebhookEndpointEntity Endpoint, WebhookSubscriptionEntity Subscription, WebhookDeliveryEntity Delivery)>
        SeedFullDeliveryAsync(
            int siteId = 1,
            string destinationUrl = "https://example.com/hook",
            int timeoutSeconds = 30)
    {
        var webhookEvent = await SeedEventAsync(siteId);
        var endpoint = await SeedEndpointAsync(siteId, destinationUrl, timeoutSeconds);
        var subscription = await SeedSubscriptionAsync(siteId, endpoint.WebhookEndpointId, webhookEvent.EventType);
        var delivery = await SeedDeliveryAsync(
            siteId,
            webhookEvent.EventId,
            subscription.WebhookSubscriptionId,
            destinationUrl);

        return (webhookEvent, endpoint, subscription, delivery);
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();

        if (File.Exists(DatabasePath))
        {
            File.Delete(DatabasePath);
        }
    }
}
