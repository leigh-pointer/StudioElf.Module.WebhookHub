using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using StudioElf.Module.WebhookHub.Enums;
using StudioElf.Module.WebhookHub.Repository;
using WebhookDeliveryEntity = StudioElf.Module.WebhookHub.Models.WebhookDelivery;
using WebhookEventEntity = StudioElf.Module.WebhookHub.Models.WebhookEvent;

namespace StudioElf.Module.WebhookHub.Tests;

public class WebhookEventRepositoryTests : IDisposable
{
    private readonly string _databasePath;
    private readonly WebhookEventRepository _repository;
    private readonly WebhookDeliveryRepository _deliveries;

    public WebhookEventRepositoryTests()
    {
        _databasePath = Path.Combine(Path.GetTempPath(), $"studioelf-webhookhub-{Guid.NewGuid():N}.db");
        var factory = new TestDbContextFactory(new TestDbContextDependencies(), _databasePath);

        using (var db = factory.CreateDbContext())
        {
            db.Database.EnsureCreated();
        }

        _repository = new WebhookEventRepository(factory);
        _deliveries = new WebhookDeliveryRepository(factory);
    }

    [Fact]
    public async Task AddEventAsync_PersistsEnvelopeFields()
    {
        var eventId = Guid.NewGuid();
        var occurredUtc = new DateTime(2026, 12, 4, 9, 30, 0, DateTimeKind.Utc);

        var saved = await _repository.AddEventAsync(new WebhookEventEntity
        {
            EventId = eventId,
            EventType = "contact.created",
            OccurredUtc = occurredUtc,
            SiteId = 3,
            ModuleId = 8,
            SchemaVersion = 2,
            Payload = "{\"contactId\":1}"
        });

        Assert.True(saved.WebhookEventId > 0);

        var persisted = await _repository.GetEventAsync(eventId, 3);
        Assert.NotNull(persisted);
        Assert.Equal("contact.created", persisted!.EventType);
        Assert.Equal(occurredUtc, persisted.OccurredUtc);
        Assert.Equal(DateTimeKind.Utc, persisted.OccurredUtc.Kind);
        Assert.Equal(3, persisted.SiteId);
        Assert.Equal(8, persisted.ModuleId);
        Assert.Equal(2, persisted.SchemaVersion);
        Assert.Equal("{\"contactId\":1}", persisted.Payload);
    }

    [Fact]
    public async Task GetEventsAsync_ReturnsOnlyEventsForRequestedSite()
    {
        await _repository.AddEventAsync(CreateEvent(1, "site.one"));
        await _repository.AddEventAsync(CreateEvent(2, "site.two"));
        await _repository.AddEventAsync(CreateEvent(1, "site.one.again"));

        var siteOneEvents = await _repository.GetEventsAsync(1);
        var siteTwoEvents = await _repository.GetEventsAsync(2);

        Assert.Equal(2, siteOneEvents.Count());
        Assert.Single(siteTwoEvents);
        Assert.All(siteOneEvents, item => Assert.Equal(1, item.SiteId));
        Assert.All(siteTwoEvents, item => Assert.Equal(2, item.SiteId));
    }

    [Fact]
    public async Task GetEventAsync_IsScopedBySite()
    {
        var eventId = Guid.NewGuid();
        await _repository.AddEventAsync(new WebhookEventEntity
        {
            EventId = eventId,
            EventType = "contact.created",
            OccurredUtc = DateTime.UtcNow,
            SiteId = 1,
            SchemaVersion = 1,
            Payload = "{}"
        });

        Assert.NotNull(await _repository.GetEventAsync(eventId, 1));
        Assert.Null(await _repository.GetEventAsync(eventId, 2));
    }

    [Fact]
    public async Task GetEventsAsync_ReturnsNewestFirst()
    {
        await _repository.AddEventAsync(CreateEvent(1, "first.event"));
        await _repository.AddEventAsync(CreateEvent(1, "second.event"));

        var events = (await _repository.GetEventsAsync(1)).ToList();

        Assert.Equal("second.event", events[0].EventType);
        Assert.Equal("first.event", events[1].EventType);
    }

    [Fact]
    public async Task AddEventAsync_DuplicateEventIdentityIsRejected()
    {
        var eventId = Guid.NewGuid();
        await _repository.AddEventAsync(new WebhookEventEntity
        {
            EventId = eventId,
            EventType = "contact.created",
            OccurredUtc = DateTime.UtcNow,
            SiteId = 1,
            SchemaVersion = 1,
            Payload = "{}"
        });

        await Assert.ThrowsAsync<DbUpdateException>(() => _repository.AddEventAsync(new WebhookEventEntity
        {
            EventId = eventId,
            EventType = "contact.duplicated",
            OccurredUtc = DateTime.UtcNow,
            SiteId = 1,
            SchemaVersion = 1,
            Payload = "{}"
        }));
    }

    [Fact]
    public async Task AddEventWithDeliveriesAsync_PersistsEventAndDeliveriesTogether()
    {
        var eventId = Guid.NewGuid();
        var delivery = CreateDelivery(eventId, 15);

        await _repository.AddEventWithDeliveriesAsync(
            CreateEvent(1, "contact.created", eventId),
            new[] { delivery });

        Assert.NotNull(await _repository.GetEventAsync(eventId, 1));
        Assert.NotNull(await _deliveries.GetDeliveryAsync(delivery.WebhookDeliveryId, 1));
    }

    [Fact]
    public async Task AddEventWithDeliveriesAsync_RollsBackEventWhenDeliveryInsertFails()
    {
        var eventId = Guid.NewGuid();
        await _deliveries.AddDeliveryAsync(CreateDelivery(eventId, 15));

        await Assert.ThrowsAsync<DbUpdateException>(() =>
            _repository.AddEventWithDeliveriesAsync(
                CreateEvent(1, "contact.created", eventId),
                new[] { CreateDelivery(eventId, 15) }));

        Assert.Null(await _repository.GetEventAsync(eventId, 1));
    }

    [Fact]
    public async Task AddEventAsync_ObservesCancellation()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => _repository.AddEventAsync(CreateEvent(1, "cancelled.event"), cancellation.Token));

        Assert.Empty(await _repository.GetEventsAsync(1));
    }

    private static WebhookEventEntity CreateEvent(int siteId, string eventType)
    {
        return CreateEvent(siteId, eventType, Guid.NewGuid());
    }

    private static WebhookEventEntity CreateEvent(int siteId, string eventType, Guid eventId)
    {
        return new WebhookEventEntity
        {
            EventId = eventId,
            EventType = eventType,
            OccurredUtc = DateTime.UtcNow,
            SiteId = siteId,
            SchemaVersion = 1,
            Payload = "{}"
        };
    }

    private static WebhookDeliveryEntity CreateDelivery(Guid eventId, int subscriptionId)
    {
        return new WebhookDeliveryEntity
        {
            SiteId = 1,
            EventId = eventId,
            WebhookSubscriptionId = subscriptionId,
            DestinationUrl = "https://example.com/hook",
            Status = WebhookDeliveryStatus.Pending,
            AttemptCount = 0,
            NextAttemptUtc = DateTime.UtcNow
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
