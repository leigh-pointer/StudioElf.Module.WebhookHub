using System;
using System.Threading.Tasks;
using Oqtane.Models;
using StudioElf.Module.WebhookHub.Events;
using StudioElf.Module.WebhookHub.Services;
using StudioElf.WebhookHub.Abstractions;
using WebhookEndpointEntity = StudioElf.Module.WebhookHub.Models.WebhookEndpoint;
using WebhookSubscriptionEntity = StudioElf.Module.WebhookHub.Models.WebhookSubscription;

namespace StudioElf.Module.WebhookHub.Tests;

public class WebhookSubscriptionServiceTests
{
    private const int _moduleId = 7;
    private const int _siteId = 5;

    private sealed class TestEvent
    {
        public int Value { get; set; }
    }

    private sealed class OrderEvent
    {
        public int Value { get; set; }
    }

    [Fact]
    public async Task AddSubscriptionAsync_ValidatesAndCanonicalisesRegisteredEventType()
    {
        var (service, subscriptions, endpoints, registry, _) = CreateService();
        var endpoint = await AddEndpointAsync(endpoints, _siteId);

        var subscription = CreateSubscription(endpoint.WebhookEndpointId);
        subscription.EventType = "CONTACT.CREATED";
        subscription.SiteId = 999;

        var saved = await service.AddSubscriptionAsync(subscription, _moduleId);

        Assert.NotNull(saved);
        Assert.Equal("contact.created", saved!.EventType);
        Assert.Equal(_siteId, saved.SiteId);
        Assert.Single(subscriptions.Subscriptions);
        Assert.True(registry.TryGetRegistration("contact.created", out _));
    }

    [Fact]
    public async Task AddSubscriptionAsync_RejectsUnregisteredEventType()
    {
        var (service, subscriptions, endpoints, _, log) = CreateService();
        var endpoint = await AddEndpointAsync(endpoints, _siteId);
        var subscription = CreateSubscription(endpoint.WebhookEndpointId);
        subscription.EventType = "unknown.event";

        Assert.Null(await service.AddSubscriptionAsync(subscription, _moduleId));
        Assert.Empty(subscriptions.Subscriptions);
        Assert.Contains(log.Entries, entry => entry.Message.Contains("Unregistered Event Type"));
    }

    [Fact]
    public async Task AddSubscriptionAsync_RejectsEndpointFromAnotherSite()
    {
        var (service, subscriptions, endpoints, _, log) = CreateService();
        var otherSiteEndpoint = await AddEndpointAsync(endpoints, _siteId + 1);

        Assert.Null(await service.AddSubscriptionAsync(
            CreateSubscription(otherSiteEndpoint.WebhookEndpointId),
            _moduleId));

        Assert.Empty(subscriptions.Subscriptions);
        Assert.Contains(log.Entries, entry => entry.Message.Contains("Unknown Endpoint"));
    }

    [Fact]
    public async Task AddSubscriptionAsync_UnauthorizedReturnsNull()
    {
        var (service, subscriptions, endpoints, _, log) = CreateService(authorized: false);
        var endpoint = await AddEndpointAsync(endpoints, _siteId);

        Assert.Null(await service.AddSubscriptionAsync(
            CreateSubscription(endpoint.WebhookEndpointId),
            _moduleId));

        Assert.Empty(subscriptions.Subscriptions);
        Assert.Contains(log.Entries, entry => entry.Message.Contains("Unauthorized"));
    }

    [Fact]
    public async Task UpdateSubscriptionAsync_CopiesAllowedFieldsAndKeepsSite()
    {
        var (service, subscriptions, endpoints, _, _) = CreateService();
        var endpoint = await AddEndpointAsync(endpoints, _siteId);
        var existing = await subscriptions.AddSubscriptionAsync(CreateSubscription(endpoint.WebhookEndpointId));
        var secondEndpoint = await AddEndpointAsync(endpoints, _siteId);

        var update = CreateSubscription(secondEndpoint.WebhookEndpointId);
        update.WebhookSubscriptionId = existing.WebhookSubscriptionId;
        update.SiteId = 999;
        update.EventType = "order.placed";
        update.IsEnabled = false;

        var saved = await service.UpdateSubscriptionAsync(update, _moduleId);

        Assert.NotNull(saved);
        Assert.Equal(existing.WebhookSubscriptionId, saved!.WebhookSubscriptionId);
        Assert.Equal(_siteId, saved.SiteId);
        Assert.Equal(secondEndpoint.WebhookEndpointId, saved.WebhookEndpointId);
        Assert.Equal("order.placed", saved.EventType);
        Assert.False(saved.IsEnabled);
    }

    [Fact]
    public async Task UpdateSubscriptionAsync_UnknownSubscriptionReturnsNull()
    {
        var (service, _, endpoints, _, _) = CreateService();
        var endpoint = await AddEndpointAsync(endpoints, _siteId);
        var update = CreateSubscription(endpoint.WebhookEndpointId);
        update.WebhookSubscriptionId = 404;

        Assert.Null(await service.UpdateSubscriptionAsync(update, _moduleId));
    }

    [Fact]
    public async Task AddSubscriptionAsync_AllowsManageSubscriptionsWithoutEdit()
    {
        var (service, subscriptions, endpoints, _, _) = CreateService(authorized: false, configurePermissions: permissions =>
        {
            permissions.Permissions["View"] = true;
            permissions.Permissions["Edit"] = false;
            permissions.Permissions["ManageSubscriptions"] = true;
        });
        var endpoint = await AddEndpointAsync(endpoints, _siteId);

        var saved = await service.AddSubscriptionAsync(CreateSubscription(endpoint.WebhookEndpointId), _moduleId);

        Assert.NotNull(saved);
        Assert.Single(subscriptions.Subscriptions);
    }

    [Fact]
    public async Task AddSubscriptionAsync_DeniesWithoutManageSubscriptionsOrEdit()
    {
        var (service, subscriptions, endpoints, _, _) = CreateService(authorized: false, configurePermissions: permissions =>
        {
            permissions.Permissions["View"] = true;
            permissions.Permissions["Edit"] = false;
            permissions.Permissions["ManageSubscriptions"] = false;
        });
        var endpoint = await AddEndpointAsync(endpoints, _siteId);

        Assert.Null(await service.AddSubscriptionAsync(CreateSubscription(endpoint.WebhookEndpointId), _moduleId));
        Assert.Empty(subscriptions.Subscriptions);
    }

    [Fact]
    public async Task GetRegisteredEventTypesAsync_ReturnsSortedRegisteredTypes()
    {
        var (service, _, _, _, _) = CreateService();

        var eventTypes = await service.GetRegisteredEventTypesAsync(_moduleId);

        Assert.Equal(new[] { "contact.created", "order.placed" }, eventTypes);
    }

    [Fact]
    public async Task GetRegisteredEventTypesAsync_UnauthorizedReturnsEmpty()
    {
        var (service, _, _, _, log) = CreateService(authorized: false);

        var eventTypes = await service.GetRegisteredEventTypesAsync(_moduleId);

        Assert.Empty(eventTypes);
        Assert.Contains(log.Entries, entry => entry.Message.Contains("Unauthorized"));
    }

    [Fact]
    public async Task GetEventTypesAsync_ReturnsSchemaVersionAndMetadata()
    {
        var (service, _, _, _, _) = CreateService();

        var eventTypes = await service.GetEventTypesAsync(_moduleId);

        Assert.Equal(2, eventTypes.Count);
        Assert.Equal("contact.created", eventTypes[0].EventType);
        Assert.Equal(2, eventTypes[0].SchemaVersion);
        Assert.Equal("Contact created", eventTypes[0].DisplayName);
        Assert.Equal("Published after contact creation.", eventTypes[0].Description);
        Assert.Equal("Test.Publisher", eventTypes[0].Publisher);
        Assert.Equal("order.placed", eventTypes[1].EventType);
        Assert.Equal(1, eventTypes[1].SchemaVersion);
        Assert.Null(eventTypes[1].DisplayName);
    }

    [Fact]
    public async Task GetEventTypesAsync_UnauthorizedReturnsEmpty()
    {
        var (service, _, _, _, log) = CreateService(authorized: false);

        Assert.Empty(await service.GetEventTypesAsync(_moduleId));
        Assert.Contains(log.Entries, entry => entry.Message.Contains("Unauthorized"));
    }

    [Fact]
    public async Task GetSubscriptionAsync_IsSiteScoped()
    {
        var (service, subscriptions, endpoints, _, _) = CreateService();
        var endpoint = await AddEndpointAsync(endpoints, _siteId);
        var existing = await subscriptions.AddSubscriptionAsync(CreateSubscription(endpoint.WebhookEndpointId));

        Assert.NotNull(await service.GetSubscriptionAsync(existing.WebhookSubscriptionId, _moduleId));
    }

    private static (
        WebhookSubscriptionService Service,
        FakeWebhookSubscriptionRepository Subscriptions,
        FakeWebhookEndpointRepository Endpoints,
        WebhookEventRegistry Registry,
        RecordingLogManager Log) CreateService(
            bool authorized = true,
            Action<FakeUserPermissions>? configurePermissions = null)
    {
        var subscriptions = new FakeWebhookSubscriptionRepository();
        var endpoints = new FakeWebhookEndpointRepository();
        var registry = new WebhookEventRegistry(new[]
        {
            new WebhookEventRegistration(
                typeof(TestEvent),
                "contact.created",
                2,
                "Contact created",
                "Published after contact creation.",
                "Test.Publisher"),
            new WebhookEventRegistration(typeof(OrderEvent), "order.placed", 1)
        });
        var log = new RecordingLogManager();
        var permissions = new FakeUserPermissions { Authorized = authorized };
        configurePermissions?.Invoke(permissions);

        var service = new WebhookSubscriptionService(
            subscriptions,
            endpoints,
            registry,
            permissions,
            new FakeTenantManager { Alias = new Alias { AliasId = 1, TenantId = 1, SiteId = _siteId } },
            log,
            TestHttpContext.CreateAccessor());

        return (service, subscriptions, endpoints, registry, log);
    }

    private static async Task<WebhookEndpointEntity> AddEndpointAsync(
        FakeWebhookEndpointRepository endpoints,
        int siteId)
    {
        return await endpoints.AddEndpointAsync(new WebhookEndpointEntity
        {
            SiteId = siteId,
            Name = "CRM",
            Url = "https://example.com/hook",
            IsEnabled = true,
            TimeoutSeconds = 30
        });
    }

    private static WebhookSubscriptionEntity CreateSubscription(int endpointId)
    {
        return new WebhookSubscriptionEntity
        {
            SiteId = _siteId,
            WebhookEndpointId = endpointId,
            EventType = "contact.created",
            IsEnabled = true
        };
    }
}
