using System;
using System.Threading.Tasks;
using Oqtane.Models;
using StudioElf.Module.WebhookHub.Services;
using WebhookDeliveryAttemptEntity = StudioElf.Module.WebhookHub.Models.WebhookDeliveryAttempt;

namespace StudioElf.Module.WebhookHub.Tests;

public class WebhookDeliveryServiceTests : IDisposable
{
    private const int _moduleId = 7;
    private const int _siteId = 5;

    private readonly DeliveryTestDatabase _database = new();
    private readonly RecordingLogManager _log = new();

    [Fact]
    public async Task GetDeliveriesAsync_ReturnsOnlyCurrentSiteDeliveries()
    {
        var siteDelivery = await _database.SeedDeliveryAsync(siteId: _siteId);
        await _database.SeedDeliveryAsync(siteId: _siteId + 1);
        var service = CreateService();

        var deliveries = await service.GetDeliveriesAsync(_moduleId);

        var delivery = Assert.Single(deliveries);
        Assert.Equal(siteDelivery.WebhookDeliveryId, delivery.WebhookDeliveryId);
        Assert.Equal(_siteId, delivery.SiteId);
    }

    [Fact]
    public async Task GetAttemptsAsync_ReturnsOnlyCurrentSiteAttempts()
    {
        var siteDelivery = await _database.SeedDeliveryAsync(siteId: _siteId);
        var otherSiteDelivery = await _database.SeedDeliveryAsync(siteId: _siteId + 1);
        var now = _database.TimeProvider.GetUtcNow().UtcDateTime;

        await _database.Attempts.AddAttemptAsync(CreateAttempt(_siteId, siteDelivery.WebhookDeliveryId, 1, now));
        await _database.Attempts.AddAttemptAsync(CreateAttempt(_siteId + 1, otherSiteDelivery.WebhookDeliveryId, 1, now));
        var service = CreateService();

        var attempts = await service.GetAttemptsAsync(siteDelivery.WebhookDeliveryId, _moduleId);

        var attempt = Assert.Single(attempts);
        Assert.Equal(_siteId, attempt.SiteId);
        Assert.Equal(siteDelivery.WebhookDeliveryId, attempt.WebhookDeliveryId);
    }

    [Fact]
    public async Task GetAttemptsAsync_CrossSiteDeliveryReturnsEmpty()
    {
        var otherSiteDelivery = await _database.SeedDeliveryAsync(siteId: _siteId + 1);
        var now = _database.TimeProvider.GetUtcNow().UtcDateTime;
        await _database.Attempts.AddAttemptAsync(CreateAttempt(_siteId + 1, otherSiteDelivery.WebhookDeliveryId, 1, now));
        var service = CreateService();

        Assert.Empty(await service.GetAttemptsAsync(otherSiteDelivery.WebhookDeliveryId, _moduleId));
    }

    [Fact]
    public async Task Unauthorized_ReturnsEmptyListsAndLogs()
    {
        var delivery = await _database.SeedDeliveryAsync(siteId: _siteId);
        var service = CreateService(authorized: false);

        Assert.Empty(await service.GetDeliveriesAsync(_moduleId));
        Assert.Empty(await service.GetAttemptsAsync(delivery.WebhookDeliveryId, _moduleId));
        Assert.Contains(_log.Entries, entry => entry.Message.Contains("Unauthorized"));
    }

    private WebhookDeliveryService CreateService(bool authorized = true)
    {
        return new WebhookDeliveryService(
            _database.Deliveries,
            _database.Attempts,
            new FakeUserPermissions { Authorized = authorized },
            new FakeTenantManager { Alias = new Alias { AliasId = 1, TenantId = 1, SiteId = _siteId } },
            _log,
            TestHttpContext.CreateAccessor());
    }

    private static WebhookDeliveryAttemptEntity CreateAttempt(
        int siteId,
        int deliveryId,
        int attemptNumber,
        DateTime startedUtc)
    {
        return new WebhookDeliveryAttemptEntity
        {
            SiteId = siteId,
            WebhookDeliveryId = deliveryId,
            AttemptNumber = attemptNumber,
            StartedUtc = startedUtc,
            CompletedUtc = startedUtc,
            DurationMilliseconds = 10,
            HttpStatusCode = 200,
            Success = true
        };
    }

    public void Dispose()
    {
        _database.Dispose();
    }
}
