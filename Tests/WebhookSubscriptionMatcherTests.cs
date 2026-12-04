using System;
using System.Threading.Tasks;
using StudioElf.Module.WebhookHub.Enums;
using StudioElf.Module.WebhookHub.Events;
using StudioElf.Module.WebhookHub.Services;
using WebhookEndpointEntity = StudioElf.Module.WebhookHub.Models.WebhookEndpoint;
using WebhookSubscriptionEntity = StudioElf.Module.WebhookHub.Models.WebhookSubscription;

namespace StudioElf.Module.WebhookHub.Tests;

public class WebhookSubscriptionMatcherTests
{
    private static readonly DateTimeOffset _now = new(2026, 12, 4, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task MatchAsync_CreatesDeliveryForEnabledSubscriptionAndEndpoint()
    {
        var endpoints = new FakeWebhookEndpointRepository();
        var subscriptions = new FakeWebhookSubscriptionRepository();
        var endpoint = await AddEndpointAsync(endpoints, 10, true);
        await subscriptions.AddSubscriptionAsync(CreateSubscription(10, endpoint.WebhookEndpointId, true));

        var matcher = CreateMatcher(endpoints, subscriptions);
        var envelope = CreateEnvelope(10);

        var deliveries = await matcher.MatchAsync(envelope);

        var delivery = Assert.Single(deliveries);
        Assert.Equal(envelope.EventId, delivery.EventId);
        Assert.Equal(10, delivery.SiteId);
        Assert.Equal("https://example.com/hook", delivery.DestinationUrl);
        Assert.Equal(WebhookDeliveryStatus.Pending, delivery.Status);
        Assert.Equal(0, delivery.AttemptCount);
        Assert.Equal(_now.UtcDateTime, delivery.NextAttemptUtc);
    }

    [Fact]
    public async Task MatchAsync_SkipsDisabledSubscriptions()
    {
        var endpoints = new FakeWebhookEndpointRepository();
        var subscriptions = new FakeWebhookSubscriptionRepository();
        var endpoint = await AddEndpointAsync(endpoints, 10, true);
        await subscriptions.AddSubscriptionAsync(CreateSubscription(10, endpoint.WebhookEndpointId, false));

        var deliveries = await CreateMatcher(endpoints, subscriptions).MatchAsync(CreateEnvelope(10));

        Assert.Empty(deliveries);
    }

    [Fact]
    public async Task MatchAsync_SkipsDisabledEndpoints()
    {
        var endpoints = new FakeWebhookEndpointRepository();
        var subscriptions = new FakeWebhookSubscriptionRepository();
        var endpoint = await AddEndpointAsync(endpoints, 10, false);
        await subscriptions.AddSubscriptionAsync(CreateSubscription(10, endpoint.WebhookEndpointId, true));

        var deliveries = await CreateMatcher(endpoints, subscriptions).MatchAsync(CreateEnvelope(10));

        Assert.Empty(deliveries);
    }

    [Fact]
    public async Task MatchAsync_ScopesSubscriptionsToEventSite()
    {
        var endpoints = new FakeWebhookEndpointRepository();
        var subscriptions = new FakeWebhookSubscriptionRepository();
        var siteOneEndpoint = await AddEndpointAsync(endpoints, 1, true);
        var siteTwoEndpoint = await AddEndpointAsync(endpoints, 2, true);
        await subscriptions.AddSubscriptionAsync(CreateSubscription(1, siteOneEndpoint.WebhookEndpointId, true));
        await subscriptions.AddSubscriptionAsync(CreateSubscription(2, siteTwoEndpoint.WebhookEndpointId, true));

        var deliveries = await CreateMatcher(endpoints, subscriptions).MatchAsync(CreateEnvelope(1));

        var delivery = Assert.Single(deliveries);
        Assert.Equal(1, delivery.SiteId);
    }

    [Fact]
    public async Task MatchAsync_CreatesOneDeliveryPerMatchingSubscription()
    {
        var endpoints = new FakeWebhookEndpointRepository();
        var subscriptions = new FakeWebhookSubscriptionRepository();
        var firstEndpoint = await AddEndpointAsync(endpoints, 1, true);
        var secondEndpoint = await AddEndpointAsync(endpoints, 1, true);
        await subscriptions.AddSubscriptionAsync(CreateSubscription(1, firstEndpoint.WebhookEndpointId, true));
        await subscriptions.AddSubscriptionAsync(CreateSubscription(1, secondEndpoint.WebhookEndpointId, true));

        var deliveries = await CreateMatcher(endpoints, subscriptions).MatchAsync(CreateEnvelope(1));

        Assert.Equal(2, deliveries.Count);
    }

    [Fact]
    public async Task MatchAsync_InvalidSiteThrows()
    {
        var matcher = CreateMatcher(new FakeWebhookEndpointRepository(), new FakeWebhookSubscriptionRepository());

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => matcher.MatchAsync(CreateEnvelope(0)));
    }

    private static WebhookSubscriptionMatcher CreateMatcher(
        FakeWebhookEndpointRepository endpoints,
        FakeWebhookSubscriptionRepository subscriptions)
    {
        return new WebhookSubscriptionMatcher(subscriptions, endpoints, new FixedTimeProvider(_now));
    }

    private static WebhookEventEnvelope CreateEnvelope(int siteId)
    {
        return new WebhookEventEnvelope
        {
            EventId = Guid.NewGuid(),
            EventType = "contact.created",
            OccurredUtc = _now.UtcDateTime,
            SiteId = siteId,
            SchemaVersion = 1,
            Payload = "{}"
        };
    }

    private static async Task<WebhookEndpointEntity> AddEndpointAsync(
        FakeWebhookEndpointRepository endpoints,
        int siteId,
        bool isEnabled)
    {
        return await endpoints.AddEndpointAsync(new WebhookEndpointEntity
        {
            SiteId = siteId,
            Name = $"Endpoint {siteId}",
            Url = "https://example.com/hook",
            IsEnabled = isEnabled,
            TimeoutSeconds = 30
        });
    }

    private static WebhookSubscriptionEntity CreateSubscription(int siteId, int endpointId, bool isEnabled)
    {
        return new WebhookSubscriptionEntity
        {
            SiteId = siteId,
            WebhookEndpointId = endpointId,
            EventType = "contact.created",
            IsEnabled = isEnabled
        };
    }
}
