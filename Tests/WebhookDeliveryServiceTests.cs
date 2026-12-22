using System;
using System.Linq;
using System.Threading.Tasks;
using Oqtane.Models;
using StudioElf.Module.WebhookHub.Enums;
using StudioElf.Module.WebhookHub.Services;
using StudioElf.Module.WebhookHub.Delivery;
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

    [Fact]
    public async Task GetDeliveriesAsync_EnrichesEventTypeAndEndpointName()
    {
        var seeded = await _database.SeedFullDeliveryAsync(siteId: _siteId);
        var service = CreateService();

        var delivery = Assert.Single(await service.GetDeliveriesAsync(_moduleId));

        Assert.Equal("contact.created", delivery.EventType);
        Assert.Equal("Test Endpoint", delivery.EndpointName);
        Assert.Equal(seeded.Delivery.WebhookDeliveryId, delivery.WebhookDeliveryId);
    }

    [Fact]
    public async Task GetDeliveriesAsync_RedactsFailureDetailsWithoutViewDiagnostics()
    {
        var seeded = await _database.SeedFullDeliveryAsync(siteId: _siteId);
        await MarkFailedAsync(seeded.Delivery);

        var viewOnly = CreateService(authorized: false, configurePermissions: permissions =>
        {
            permissions.Permissions["View"] = true;
            permissions.Permissions["Edit"] = false;
            permissions.Permissions["ViewDiagnostics"] = false;
        });

        var redacted = Assert.Single(await viewOnly.GetDeliveriesAsync(_moduleId));
        Assert.Null(redacted.LastError);
        Assert.Null(redacted.LastFailureCategory);
        Assert.Equal("contact.created", redacted.EventType);

        var diagnostics = CreateService(authorized: false, configurePermissions: permissions =>
        {
            permissions.Permissions["View"] = true;
            permissions.Permissions["Edit"] = false;
            permissions.Permissions["ViewDiagnostics"] = true;
        });

        var detailed = Assert.Single(await diagnostics.GetDeliveriesAsync(_moduleId));
        Assert.Equal("HTTP status 503.", detailed.LastError);
        Assert.Equal("HttpStatus", detailed.LastFailureCategory);
    }

    [Fact]
    public async Task GetAttemptsAsync_RequiresViewDiagnosticsCapability()
    {
        var seeded = await _database.SeedFullDeliveryAsync(siteId: _siteId);
        var now = _database.TimeProvider.GetUtcNow().UtcDateTime;
        await _database.Attempts.AddAttemptAsync(CreateAttempt(_siteId, seeded.Delivery.WebhookDeliveryId, 1, now));

        var viewOnly = CreateService(authorized: false, configurePermissions: permissions =>
        {
            permissions.Permissions["View"] = true;
            permissions.Permissions["Edit"] = false;
            permissions.Permissions["ViewDiagnostics"] = false;
        });
        Assert.Empty(await viewOnly.GetAttemptsAsync(seeded.Delivery.WebhookDeliveryId, _moduleId));

        var diagnostics = CreateService(authorized: false, configurePermissions: permissions =>
        {
            permissions.Permissions["View"] = true;
            permissions.Permissions["Edit"] = false;
            permissions.Permissions["ViewDiagnostics"] = true;
        });
        Assert.Single(await diagnostics.GetAttemptsAsync(seeded.Delivery.WebhookDeliveryId, _moduleId));
    }

    [Fact]
    public async Task RetryDeliveryAsync_RequeuesFailedDeliveryPreservingAttempts()
    {
        var seeded = await _database.SeedFullDeliveryAsync(siteId: _siteId);
        await MarkFailedAsync(seeded.Delivery);
        var now = _database.TimeProvider.GetUtcNow().UtcDateTime;
        await _database.Attempts.AddAttemptAsync(CreateAttempt(_siteId, seeded.Delivery.WebhookDeliveryId, 1, now));
        var service = CreateRetryService();

        var result = await service.RetryDeliveryAsync(seeded.Delivery.WebhookDeliveryId, _moduleId);

        Assert.NotNull(result);
        Assert.Equal(WebhookDeliveryStatus.RetryScheduled, result!.Status);
        Assert.Equal(now, result.NextAttemptUtc);
        Assert.Equal(2, result.AttemptCount);
        Assert.Equal(seeded.Event.EventId, result.EventId);
        Assert.Null(result.LeaseId);
        Assert.Single(await _database.Attempts.GetAttemptsAsync(seeded.Delivery.WebhookDeliveryId, _siteId));
        Assert.Contains(_log.Entries, entry => entry.Message.Contains("Manual retry requested"));
    }

    [Fact]
    public async Task RetryDeliveryAsync_RejectsNonFailedDelivery()
    {
        var seeded = await _database.SeedFullDeliveryAsync(siteId: _siteId);
        seeded.Delivery.Status = WebhookDeliveryStatus.Succeeded;
        await _database.Deliveries.UpdateDeliveryAsync(seeded.Delivery);
        var service = CreateRetryService();

        Assert.Null(await service.RetryDeliveryAsync(seeded.Delivery.WebhookDeliveryId, _moduleId));
    }

    [Fact]
    public async Task RetryDeliveryAsync_RejectsCrossSiteDelivery()
    {
        var seeded = await _database.SeedFullDeliveryAsync(siteId: _siteId + 1);
        await MarkFailedAsync(seeded.Delivery);
        var service = CreateRetryService();

        Assert.Null(await service.RetryDeliveryAsync(seeded.Delivery.WebhookDeliveryId, _moduleId));
        var persisted = await _database.Deliveries.GetDeliveryAsync(seeded.Delivery.WebhookDeliveryId, _siteId + 1);
        Assert.Equal(WebhookDeliveryStatus.Failed, persisted.Status);
    }

    [Fact]
    public async Task RetryDeliveryAsync_RequiresRetryCapability()
    {
        var seeded = await _database.SeedFullDeliveryAsync(siteId: _siteId);
        await MarkFailedAsync(seeded.Delivery);
        var service = CreateService(authorized: false, configurePermissions: permissions =>
        {
            permissions.Permissions["View"] = true;
            permissions.Permissions["Edit"] = false;
            permissions.Permissions["RetryDeliveries"] = false;
        });

        Assert.Null(await service.RetryDeliveryAsync(seeded.Delivery.WebhookDeliveryId, _moduleId));
        var persisted = await _database.Deliveries.GetDeliveryAsync(seeded.Delivery.WebhookDeliveryId, _siteId);
        Assert.Equal(WebhookDeliveryStatus.Failed, persisted.Status);
    }

    [Fact]
    public async Task RetryDeliveryAsync_RejectsDisabledEndpointOrMissingSecret()
    {
        var seeded = await _database.SeedFullDeliveryAsync(siteId: _siteId);
        await MarkFailedAsync(seeded.Delivery);
        var service = CreateRetryService();

        seeded.Endpoint.IsEnabled = false;
        await _database.Endpoints.UpdateEndpointAsync(seeded.Endpoint);
        Assert.Null(await service.RetryDeliveryAsync(seeded.Delivery.WebhookDeliveryId, _moduleId));

        seeded.Endpoint.IsEnabled = true;
        seeded.Endpoint.ProtectedSecret = null;
        await _database.Endpoints.UpdateEndpointAsync(seeded.Endpoint);
        Assert.Null(await service.RetryDeliveryAsync(seeded.Delivery.WebhookDeliveryId, _moduleId));
    }

    [Fact]
    public async Task RetryDeliveryAsync_RejectsDestinationPolicyFailure()
    {
        var seeded = await _database.SeedFullDeliveryAsync(siteId: _siteId);
        seeded.Delivery.DestinationUrl = "http://example.com/hook";
        await _database.Deliveries.UpdateDeliveryAsync(seeded.Delivery);
        await MarkFailedAsync(seeded.Delivery);
        var service = CreateService(
            authorized: false,
            configurePermissions: permissions =>
            {
                permissions.Permissions["View"] = true;
                permissions.Permissions["Edit"] = false;
                permissions.Permissions["RetryDeliveries"] = true;
            },
            destinationValidator: new FakeDestinationValidator { Allow = false });

        Assert.Null(await service.RetryDeliveryAsync(seeded.Delivery.WebhookDeliveryId, _moduleId));
    }

    [Fact]
    public async Task RetryDeliveryAsync_ConcurrentRequestsAllowOnlyOneRequeue()
    {
        var seeded = await _database.SeedFullDeliveryAsync(siteId: _siteId);
        await MarkFailedAsync(seeded.Delivery);
        var service = CreateRetryService();

        var results = await Task.WhenAll(
            service.RetryDeliveryAsync(seeded.Delivery.WebhookDeliveryId, _moduleId),
            service.RetryDeliveryAsync(seeded.Delivery.WebhookDeliveryId, _moduleId));

        Assert.Single(results, item => item != null);
        var persisted = await _database.Deliveries.GetDeliveryAsync(seeded.Delivery.WebhookDeliveryId, _siteId);
        Assert.Equal(WebhookDeliveryStatus.RetryScheduled, persisted.Status);
    }

    private WebhookDeliveryService CreateRetryService()
    {
        return CreateService(authorized: false, configurePermissions: permissions =>
        {
            permissions.Permissions["View"] = true;
            permissions.Permissions["Edit"] = false;
            permissions.Permissions["RetryDeliveries"] = true;
        });
    }

    private async Task MarkFailedAsync(StudioElf.Module.WebhookHub.Models.WebhookDelivery delivery)
    {
        delivery.Status = WebhookDeliveryStatus.Failed;
        delivery.AttemptCount = 2;
        delivery.LastError = "HTTP status 503.";
        delivery.LastFailureCategory = "HttpStatus";
        await _database.Deliveries.UpdateDeliveryAsync(delivery);
    }

    private WebhookDeliveryService CreateService(
        bool authorized = true,
        Action<FakeUserPermissions>? configurePermissions = null,
        FakeDestinationValidator? destinationValidator = null)
    {
        var permissions = new FakeUserPermissions { Authorized = authorized };
        configurePermissions?.Invoke(permissions);

        return new WebhookDeliveryService(
            _database.Deliveries,
            _database.Attempts,
            _database.Events,
            _database.Subscriptions,
            _database.Endpoints,
            destinationValidator ?? new FakeDestinationValidator(),
            permissions,
            new FakeTenantManager { Alias = new Alias { AliasId = 1, TenantId = 1, SiteId = _siteId } },
            _log,
            TestHttpContext.CreateAccessor(),
            _database.TimeProvider);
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
