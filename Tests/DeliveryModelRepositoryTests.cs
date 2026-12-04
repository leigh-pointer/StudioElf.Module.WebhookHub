using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using StudioElf.Module.WebhookHub.Enums;
using StudioElf.Module.WebhookHub.Repository;
using WebhookDeliveryEntity = StudioElf.Module.WebhookHub.Models.WebhookDelivery;
using WebhookDeliveryAttemptEntity = StudioElf.Module.WebhookHub.Models.WebhookDeliveryAttempt;
using WebhookEndpointEntity = StudioElf.Module.WebhookHub.Models.WebhookEndpoint;
using WebhookSubscriptionEntity = StudioElf.Module.WebhookHub.Models.WebhookSubscription;

namespace StudioElf.Module.WebhookHub.Tests;

public class DeliveryModelRepositoryTests : IDisposable
{
    private readonly string _databasePath;
    private readonly WebhookEndpointRepository _endpoints;
    private readonly WebhookSubscriptionRepository _subscriptions;
    private readonly WebhookDeliveryRepository _deliveries;
    private readonly WebhookDeliveryAttemptRepository _attempts;

    public DeliveryModelRepositoryTests()
    {
        _databasePath = Path.Combine(Path.GetTempPath(), $"studioelf-webhookhub-delivery-{Guid.NewGuid():N}.db");
        var factory = new TestDbContextFactory(new TestDbContextDependencies(), _databasePath);

        using (var db = factory.CreateDbContext())
        {
            db.Database.EnsureCreated();
        }

        _endpoints = new WebhookEndpointRepository(factory);
        _subscriptions = new WebhookSubscriptionRepository(factory);
        _deliveries = new WebhookDeliveryRepository(factory);
        _attempts = new WebhookDeliveryAttemptRepository(factory);
    }

    [Fact]
    public async Task Endpoint_AddAndReadAreSiteScoped()
    {
        var first = await AddEndpointAsync(1, "Site One");
        await AddEndpointAsync(2, "Site Two");

        var siteOneEndpoints = await _endpoints.GetEndpointsAsync(1);
        Assert.Single(siteOneEndpoints);
        Assert.Equal(first.WebhookEndpointId, siteOneEndpoints.Single().WebhookEndpointId);

        Assert.NotNull(await _endpoints.GetEndpointAsync(first.WebhookEndpointId, 1));
        Assert.Null(await _endpoints.GetEndpointAsync(first.WebhookEndpointId, 2));
    }

    [Fact]
    public async Task Endpoint_UpdatePersistsChanges()
    {
        var endpoint = await AddEndpointAsync(1, "Original");
        endpoint.Name = "Updated";
        endpoint.IsEnabled = false;

        await _endpoints.UpdateEndpointAsync(endpoint);

        var persisted = await _endpoints.GetEndpointAsync(endpoint.WebhookEndpointId, 1);
        Assert.NotNull(persisted);
        Assert.Equal("Updated", persisted!.Name);
        Assert.False(persisted.IsEnabled);
    }

    [Fact]
    public async Task Endpoint_DeleteIsSiteScoped()
    {
        var endpoint = await AddEndpointAsync(1, "Site One");

        await _endpoints.DeleteEndpointAsync(endpoint.WebhookEndpointId, 2);
        Assert.NotNull(await _endpoints.GetEndpointAsync(endpoint.WebhookEndpointId, 1));

        await _endpoints.DeleteEndpointAsync(endpoint.WebhookEndpointId, 1);
        Assert.Null(await _endpoints.GetEndpointAsync(endpoint.WebhookEndpointId, 1));
    }

    [Fact]
    public async Task Subscription_DuplicateSiteEndpointEventTypeIsRejected()
    {
        var endpoint = await AddEndpointAsync(1, "Site One");
        await _subscriptions.AddSubscriptionAsync(CreateSubscription(1, endpoint.WebhookEndpointId, "contact.created"));

        await Assert.ThrowsAsync<DbUpdateException>(() =>
            _subscriptions.AddSubscriptionAsync(CreateSubscription(1, endpoint.WebhookEndpointId, "contact.created")));
    }

    [Fact]
    public async Task Subscription_EnabledQueryFiltersBySiteEventTypeAndState()
    {
        var endpoint = await AddEndpointAsync(1, "Site One");
        var otherEndpoint = await AddEndpointAsync(2, "Site Two");

        await _subscriptions.AddSubscriptionAsync(CreateSubscription(1, endpoint.WebhookEndpointId, "contact.created", true));
        await _subscriptions.AddSubscriptionAsync(CreateSubscription(1, endpoint.WebhookEndpointId, "contact.created.disabled", false));
        await _subscriptions.AddSubscriptionAsync(CreateSubscription(1, endpoint.WebhookEndpointId, "order.placed", true));
        await _subscriptions.AddSubscriptionAsync(CreateSubscription(2, otherEndpoint.WebhookEndpointId, "contact.created", true));

        var matches = await _subscriptions.GetEnabledSubscriptionsAsync(1, "contact.created");

        Assert.Single(matches);
        Assert.Equal(1, matches.Single().SiteId);
        Assert.True(matches.Single().IsEnabled);
    }

    [Fact]
    public async Task Subscription_ReadsAreSiteScoped()
    {
        var endpoint = await AddEndpointAsync(1, "Site One");
        var subscription = await _subscriptions.AddSubscriptionAsync(
            CreateSubscription(1, endpoint.WebhookEndpointId, "contact.created"));

        Assert.NotNull(await _subscriptions.GetSubscriptionAsync(subscription.WebhookSubscriptionId, 1));
        Assert.Null(await _subscriptions.GetSubscriptionAsync(subscription.WebhookSubscriptionId, 2));
    }

    [Fact]
    public async Task Delivery_DuplicateEventAndSubscriptionIsRejected()
    {
        var eventId = Guid.NewGuid();
        await _deliveries.AddDeliveryAsync(CreateDelivery(1, eventId, 10));
        await _deliveries.AddDeliveryAsync(CreateDelivery(1, eventId, 11));

        await Assert.ThrowsAsync<DbUpdateException>(() =>
            _deliveries.AddDeliveryAsync(CreateDelivery(1, eventId, 10)));
    }

    [Fact]
    public async Task Delivery_ReadsAreSiteScoped()
    {
        var delivery = await _deliveries.AddDeliveryAsync(CreateDelivery(1, Guid.NewGuid(), 10));

        Assert.NotNull(await _deliveries.GetDeliveryAsync(delivery.WebhookDeliveryId, 1));
        Assert.Null(await _deliveries.GetDeliveryAsync(delivery.WebhookDeliveryId, 2));
        Assert.Single(await _deliveries.GetDeliveriesAsync(1));
        Assert.Empty(await _deliveries.GetDeliveriesAsync(2));
    }

    [Fact]
    public async Task Delivery_UpdatePersistsStatusAndLeaseWithUtcTimestamps()
    {
        var delivery = await _deliveries.AddDeliveryAsync(CreateDelivery(1, Guid.NewGuid(), 10));
        var leaseId = Guid.NewGuid();
        var leaseUntilUtc = new DateTime(2026, 12, 4, 12, 0, 0, DateTimeKind.Utc);

        delivery.Status = WebhookDeliveryStatus.Processing;
        delivery.AttemptCount = 1;
        delivery.LeaseId = leaseId;
        delivery.LeaseUntilUtc = leaseUntilUtc;
        await _deliveries.UpdateDeliveryAsync(delivery);

        var persisted = await _deliveries.GetDeliveryAsync(delivery.WebhookDeliveryId, 1);
        Assert.NotNull(persisted);
        Assert.Equal(WebhookDeliveryStatus.Processing, persisted!.Status);
        Assert.Equal(1, persisted.AttemptCount);
        Assert.Equal(leaseId, persisted.LeaseId);
        Assert.Equal(leaseUntilUtc, persisted.LeaseUntilUtc);
        Assert.Equal(DateTimeKind.Utc, persisted.LeaseUntilUtc!.Value.Kind);
    }

    [Fact]
    public async Task Attempt_AddAndReadAreSiteScopedAndOrdered()
    {
        var delivery = await _deliveries.AddDeliveryAsync(CreateDelivery(1, Guid.NewGuid(), 10));

        await _attempts.AddAttemptAsync(CreateAttempt(1, delivery.WebhookDeliveryId, 2));
        await _attempts.AddAttemptAsync(CreateAttempt(1, delivery.WebhookDeliveryId, 1));

        var attempts = (await _attempts.GetAttemptsAsync(delivery.WebhookDeliveryId, 1)).ToList();
        Assert.Equal(2, attempts.Count);
        Assert.Equal(new[] { 1, 2 }, attempts.Select(item => item.AttemptNumber));

        Assert.Empty(await _attempts.GetAttemptsAsync(delivery.WebhookDeliveryId, 2));
    }

    private async Task<WebhookEndpointEntity> AddEndpointAsync(int siteId, string name)
    {
        return await _endpoints.AddEndpointAsync(new WebhookEndpointEntity
        {
            SiteId = siteId,
            Name = name,
            Url = $"https://example.com/{siteId}",
            IsEnabled = true,
            TimeoutSeconds = 30
        });
    }

    private static WebhookSubscriptionEntity CreateSubscription(
        int siteId,
        int endpointId,
        string eventType,
        bool isEnabled = true)
    {
        return new WebhookSubscriptionEntity
        {
            SiteId = siteId,
            WebhookEndpointId = endpointId,
            EventType = eventType,
            IsEnabled = isEnabled
        };
    }

    private static WebhookDeliveryEntity CreateDelivery(int siteId, Guid eventId, int subscriptionId)
    {
        return new WebhookDeliveryEntity
        {
            SiteId = siteId,
            EventId = eventId,
            WebhookSubscriptionId = subscriptionId,
            DestinationUrl = "https://example.com/hook",
            Status = WebhookDeliveryStatus.Pending,
            AttemptCount = 0,
            NextAttemptUtc = DateTime.UtcNow
        };
    }

    private static WebhookDeliveryAttemptEntity CreateAttempt(int siteId, int deliveryId, int attemptNumber)
    {
        return new WebhookDeliveryAttemptEntity
        {
            SiteId = siteId,
            WebhookDeliveryId = deliveryId,
            AttemptNumber = attemptNumber,
            StartedUtc = DateTime.UtcNow,
            DurationMilliseconds = 15,
            Success = attemptNumber == 1,
            HttpStatusCode = attemptNumber == 1 ? 200 : 500,
            Error = attemptNumber == 1 ? null : "Server error"
        };
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();

        if (File.Exists(_databasePath))
        {
            File.Delete(_databasePath);
        }
    }
}
