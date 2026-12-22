using System;
using System.Threading.Tasks;
using Oqtane.Models;
using StudioElf.Module.WebhookHub.Services;
using WebhookEndpointEntity = StudioElf.Module.WebhookHub.Models.WebhookEndpoint;

namespace StudioElf.Module.WebhookHub.Tests;

public class WebhookEndpointServiceTests
{
    private const int _moduleId = 7;
    private const int _siteId = 5;

    [Fact]
    public async Task AddEndpointAsync_ForcesAmbientSiteAndDefaultsTimeout()
    {
        var (service, endpoints, _) = CreateService();
        var endpoint = CreateEndpoint();
        endpoint.SiteId = 999;
        endpoint.TimeoutSeconds = 0;

        var saved = await service.AddEndpointAsync(endpoint, _moduleId);

        Assert.NotNull(saved);
        Assert.Equal(_siteId, saved!.SiteId);
        Assert.Equal(30, saved.TimeoutSeconds);
        Assert.Single(endpoints.Endpoints);
    }

    [Fact]
    public async Task AddEndpointAsync_RejectsNonHttpsUrl()
    {
        var (service, endpoints, log) = CreateService();
        var endpoint = CreateEndpoint();
        endpoint.Url = "http://example.com/hook";

        var saved = await service.AddEndpointAsync(endpoint, _moduleId);

        Assert.Null(saved);
        Assert.Empty(endpoints.Endpoints);
        Assert.Contains(log.Entries, entry => entry.Message.Contains("Non-HTTPS"));
    }

    [Fact]
    public async Task AddEndpointAsync_RejectsUrlCredentials()
    {
        var (service, endpoints, log) = CreateService();
        var endpoint = CreateEndpoint();
        endpoint.Url = "https://user:secret@example.com/hook";

        Assert.Null(await service.AddEndpointAsync(endpoint, _moduleId));
        Assert.Empty(endpoints.Endpoints);
        Assert.DoesNotContain(log.Entries, entry => entry.Message.Contains("secret"));
    }

    [Fact]
    public async Task AddEndpointAsync_RejectsInvalidTimeout()
    {
        var (service, endpoints, _) = CreateService();
        var endpoint = CreateEndpoint();
        endpoint.TimeoutSeconds = 601;

        Assert.Null(await service.AddEndpointAsync(endpoint, _moduleId));
        Assert.Empty(endpoints.Endpoints);
    }

    [Fact]
    public async Task AddEndpointAsync_UnauthorizedReturnsNull()
    {
        var (service, endpoints, log) = CreateService(authorized: false);

        Assert.Null(await service.AddEndpointAsync(CreateEndpoint(), _moduleId));
        Assert.Empty(endpoints.Endpoints);
        Assert.Contains(log.Entries, entry => entry.Message.Contains("Unauthorized"));
    }

    [Fact]
    public async Task GetEndpointsAsync_UnauthorizedReturnsEmpty()
    {
        var (service, endpoints, _) = CreateService(authorized: false);
        await endpoints.AddEndpointAsync(CreateEndpoint());

        Assert.Empty(await service.GetEndpointsAsync(_moduleId));
    }

    [Fact]
    public async Task UpdateEndpointAsync_CopiesAllowedFieldsAndKeepsSite()
    {
        var (service, endpoints, _) = CreateService();
        var existing = await endpoints.AddEndpointAsync(CreateEndpoint());

        var update = CreateEndpoint();
        update.WebhookEndpointId = existing.WebhookEndpointId;
        update.SiteId = 999;
        update.Name = "Updated";
        update.Url = "https://updated.example.com/hook";
        update.IsEnabled = false;
        update.TimeoutSeconds = 45;

        var saved = await service.UpdateEndpointAsync(update, _moduleId);

        Assert.NotNull(saved);
        Assert.Equal(existing.WebhookEndpointId, saved!.WebhookEndpointId);
        Assert.Equal(_siteId, saved.SiteId);
        Assert.Equal("Updated", saved.Name);
        Assert.Equal("https://updated.example.com/hook", saved.Url);
        Assert.False(saved.IsEnabled);
        Assert.Equal(45, saved.TimeoutSeconds);
    }

    [Fact]
    public async Task UpdateEndpointAsync_UnknownEndpointReturnsNull()
    {
        var (service, _, log) = CreateService();
        var update = CreateEndpoint();
        update.WebhookEndpointId = 404;

        Assert.Null(await service.UpdateEndpointAsync(update, _moduleId));
        Assert.Contains(log.Entries, entry => entry.Message.Contains("Unknown Endpoint"));
    }

    [Fact]
    public async Task DeleteEndpointAsync_IsSiteScoped()
    {
        var (service, endpoints, _) = CreateService();
        var existing = await endpoints.AddEndpointAsync(CreateEndpoint());

        await service.DeleteEndpointAsync(existing.WebhookEndpointId, _moduleId);

        Assert.Empty(endpoints.Endpoints);
    }

    private static (WebhookEndpointService Service, FakeWebhookEndpointRepository Endpoints, RecordingLogManager Log) CreateService(
        bool authorized = true)
    {
        var endpoints = new FakeWebhookEndpointRepository();
        var log = new RecordingLogManager();
        var service = new WebhookEndpointService(
            endpoints,
            new FakeUserPermissions { Authorized = authorized },
            new FakeTenantManager { Alias = new Alias { AliasId = 1, TenantId = 1, SiteId = _siteId } },
            log,
            TestHttpContext.CreateAccessor());

        return (service, endpoints, log);
    }

    private static WebhookEndpointEntity CreateEndpoint()
    {
        return new WebhookEndpointEntity
        {
            SiteId = _siteId,
            Name = "CRM",
            Url = "https://example.com/hook",
            IsEnabled = true,
            TimeoutSeconds = 30
        };
    }
}
