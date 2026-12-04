using System;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Oqtane.Models;
using StudioElf.Module.WebhookHub.Events;
using StudioElf.Module.WebhookHub.Services;
using StudioElf.WebhookHub.Abstractions;

namespace StudioElf.Module.WebhookHub.Tests;

public class WebhookEventCaptureServiceTests
{
    private sealed class RegisteredEvent
    {
        public int Value { get; set; }
    }

    private sealed class UnregisteredEvent
    {
        public int Value { get; set; }
    }

    private static readonly DateTimeOffset _now = new(2026, 12, 4, 10, 15, 30, TimeSpan.Zero);

    private static (WebhookEventCaptureService Service, FakeWebhookEventRepository Repository, RecordingLogManager Log) CreateService(
        int? siteId = 10)
    {
        var registry = new WebhookEventRegistry();
        registry.Register<RegisteredEvent>("registered.event", 2);

        var repository = new FakeWebhookEventRepository();
        var log = new RecordingLogManager();
        var tenantManager = new FakeTenantManager
        {
            Alias = siteId.HasValue
                ? new Alias { AliasId = 1, TenantId = 1, SiteId = siteId.Value }
                : null
        };

        var service = new WebhookEventCaptureService(
            registry,
            repository,
            new FakeSubscriptionMatcher(),
            new WebhookEventEnvelopeFactory(new FixedTimeProvider(_now)),
            tenantManager,
            log);

        return (service, repository, log);
    }

    [Fact]
    public async Task PublishAsync_PersistsCapturedEvent()
    {
        var (service, repository, _) = CreateService(siteId: 12);

        await service.PublishAsync(new RegisteredEvent { Value = 42 });

        var captured = Assert.Single(repository.Events);
        Assert.NotEqual(Guid.Empty, captured.EventId);
        Assert.Equal("registered.event", captured.EventType);
        Assert.Equal(_now.UtcDateTime, captured.OccurredUtc);
        Assert.Equal(DateTimeKind.Utc, captured.OccurredUtc.Kind);
        Assert.Equal(12, captured.SiteId);
        Assert.Null(captured.ModuleId);
        Assert.Equal(2, captured.SchemaVersion);

        using var payload = JsonDocument.Parse(captured.Payload);
        Assert.Equal(42, payload.RootElement.GetProperty("value").GetInt32());
    }

    [Fact]
    public async Task PublishAsync_GeneratesUniqueEventIdentityPerPublish()
    {
        var (service, repository, _) = CreateService();

        await service.PublishAsync(new RegisteredEvent { Value = 1 });
        await service.PublishAsync(new RegisteredEvent { Value = 2 });

        Assert.Equal(2, repository.Events.Count);
        Assert.NotEqual(repository.Events[0].EventId, repository.Events[1].EventId);
    }

    [Fact]
    public async Task PublishAsync_WithContext_AssociatesModuleId()
    {
        var (service, repository, _) = CreateService();

        await service.PublishAsync(
            new RegisteredEvent { Value = 1 },
            new WebhookEventPublishContext { ModuleId = 99 });

        Assert.Equal(99, Assert.Single(repository.Events).ModuleId);
    }

    [Fact]
    public async Task PublishAsync_UnregisteredEventThrowsAndDoesNotPersist()
    {
        var (service, repository, log) = CreateService();

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.PublishAsync(new UnregisteredEvent()));

        Assert.Contains(nameof(UnregisteredEvent), exception.Message);
        Assert.Empty(repository.Events);
        Assert.Contains(log.Entries, entry => entry.Message.Contains("not registered"));
    }

    [Fact]
    public async Task PublishAsync_NullEventThrows()
    {
        var (service, repository, _) = CreateService();

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => service.PublishAsync<RegisteredEvent>(null!));

        Assert.Empty(repository.Events);
    }

    [Fact]
    public async Task PublishAsync_MissingSiteContextThrowsAndDoesNotPersist()
    {
        var (service, repository, log) = CreateService(siteId: null);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.PublishAsync(new RegisteredEvent()));

        Assert.Contains("site context", exception.Message);
        Assert.Empty(repository.Events);
        Assert.Contains(log.Entries, entry => entry.Message.Contains("originating site"));
    }

    [Fact]
    public async Task PublishAsync_CancelledTokenDoesNotPersist()
    {
        var (service, repository, _) = CreateService();
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => service.PublishAsync(new RegisteredEvent(), cancellation.Token));

        Assert.Empty(repository.Events);
    }

    [Fact]
    public async Task PublishAsync_PersistsMatchedDeliveryRecords()
    {
        var endpoints = new FakeWebhookEndpointRepository();
        var subscriptions = new FakeWebhookSubscriptionRepository();
        var repository = new FakeWebhookEventRepository();
        var registry = new WebhookEventRegistry();
        registry.Register<RegisteredEvent>("registered.event");
        var log = new RecordingLogManager();

        var endpoint = await endpoints.AddEndpointAsync(new Models.WebhookEndpoint
        {
            SiteId = 10,
            Name = "CRM",
            Url = "https://example.com/hooks/crm",
            IsEnabled = true,
            TimeoutSeconds = 30
        });

        await subscriptions.AddSubscriptionAsync(new Models.WebhookSubscription
        {
            SiteId = 10,
            WebhookEndpointId = endpoint.WebhookEndpointId,
            EventType = "registered.event",
            IsEnabled = true
        });

        var matcher = new WebhookSubscriptionMatcher(subscriptions, endpoints, new FixedTimeProvider(_now));
        var service = new WebhookEventCaptureService(
            registry,
            repository,
            matcher,
            new WebhookEventEnvelopeFactory(new FixedTimeProvider(_now)),
            new FakeTenantManager { Alias = new Alias { TenantId = 1, SiteId = 10 } },
            log);

        await service.PublishAsync(new RegisteredEvent { Value = 5 });

        var captured = Assert.Single(repository.Events);
        var delivery = Assert.Single(repository.Deliveries);
        Assert.Equal(captured.EventId, delivery.EventId);
        Assert.Equal(10, delivery.SiteId);
        Assert.Equal("https://example.com/hooks/crm", delivery.DestinationUrl);
        Assert.Equal(Enums.WebhookDeliveryStatus.Pending, delivery.Status);
        Assert.Equal(0, delivery.AttemptCount);
        Assert.Equal(_now.UtcDateTime, delivery.NextAttemptUtc);
    }

    [Fact]
    public async Task PublishAsync_PersistenceFailurePropagates()
    {
        var (service, repository, _) = CreateService();
        repository.PersistException = new InvalidOperationException("database unavailable");

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.PublishAsync(new RegisteredEvent()));

        Assert.Empty(repository.Events);
        Assert.Empty(repository.Deliveries);
    }

    [Fact]
    public async Task PublishAsync_KeepsSitesIsolated()
    {
        var repository = new FakeWebhookEventRepository();
        var registry = new WebhookEventRegistry();
        registry.Register<RegisteredEvent>("registered.event");
        var log = new RecordingLogManager();

        var siteOne = new WebhookEventCaptureService(
            registry,
            repository,
            new FakeSubscriptionMatcher(),
            new WebhookEventEnvelopeFactory(new FixedTimeProvider(_now)),
            new FakeTenantManager { Alias = new Alias { TenantId = 1, SiteId = 1 } },
            log);

        var siteTwo = new WebhookEventCaptureService(
            registry,
            repository,
            new FakeSubscriptionMatcher(),
            new WebhookEventEnvelopeFactory(new FixedTimeProvider(_now)),
            new FakeTenantManager { Alias = new Alias { TenantId = 1, SiteId = 2 } },
            log);

        await siteOne.PublishAsync(new RegisteredEvent { Value = 1 });
        await siteTwo.PublishAsync(new RegisteredEvent { Value = 2 });

        Assert.Equal(2, repository.Events.Count);
        Assert.Single(await repository.GetEventsAsync(1));
        Assert.Single(await repository.GetEventsAsync(2));
        Assert.Equal(1, (await repository.GetEventsAsync(1)).Single().SiteId);
        Assert.Equal(2, (await repository.GetEventsAsync(2)).Single().SiteId);
    }
}
