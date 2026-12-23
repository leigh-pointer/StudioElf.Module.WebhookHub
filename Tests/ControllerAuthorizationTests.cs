using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Oqtane.Shared;
using StudioElf.Module.WebhookHub.Controllers;
using StudioElf.Module.WebhookHub.Services;
using WebhookDeliveryEntity = StudioElf.Module.WebhookHub.Models.WebhookDelivery;
using WebhookDeliveryAttemptEntity = StudioElf.Module.WebhookHub.Models.WebhookDeliveryAttempt;
using WebhookEndpointEntity = StudioElf.Module.WebhookHub.Models.WebhookEndpoint;
using WebhookEndpointSecretResultEntity = StudioElf.Module.WebhookHub.Models.WebhookEndpointSecretResult;
using WebhookSubscriptionEntity = StudioElf.Module.WebhookHub.Models.WebhookSubscription;

namespace StudioElf.Module.WebhookHub.Tests;

public class ControllerAuthorizationTests
{
    private const int _moduleId = 7;

    [Fact]
    public async Task EndpointPost_RejectsMismatchedAuthModuleWithoutCallingService()
    {
        var (controller, service, httpContext) = CreateEndpointController("authmoduleid=999", isHost: false);

        var result = await controller.Post(CreateEndpoint(), _moduleId.ToString());

        Assert.Null(result);
        Assert.Equal((int)System.Net.HttpStatusCode.Forbidden, httpContext.Response.StatusCode);
        Assert.Equal(0, service.AddCalls);
    }

    [Fact]
    public async Task EndpointPost_AllowsAuthorizedModuleEntity()
    {
        var (controller, service, _) = CreateEndpointController($"authmoduleid={_moduleId}", isHost: false);

        var result = await controller.Post(CreateEndpoint(), _moduleId.ToString());

        Assert.NotNull(result);
        Assert.Equal(1, service.AddCalls);
    }

    [Fact]
    public async Task EndpointRotateSecret_RejectsMismatchedAuthModule()
    {
        var (controller, service, httpContext) = CreateEndpointController("authmoduleid=999", isHost: false);

        var result = await controller.RotateSecret(5, _moduleId);

        Assert.Null(result);
        Assert.Equal((int)System.Net.HttpStatusCode.Forbidden, httpContext.Response.StatusCode);
        Assert.Equal(0, service.RotateCalls);
    }

    [Fact]
    public async Task EndpointRotateSecret_AllowsHostRole()
    {
        var (controller, service, _) = CreateEndpointController(string.Empty, isHost: true);

        await controller.RotateSecret(5, _moduleId);

        Assert.Equal(1, service.RotateCalls);
    }

    [Fact]
    public async Task SubscriptionPost_RejectsMismatchedAuthModule()
    {
        var (controller, service, httpContext) = CreateSubscriptionController("authmoduleid=999", isHost: false);

        var result = await controller.Post(CreateSubscription(), _moduleId.ToString());

        Assert.Null(result);
        Assert.Equal((int)System.Net.HttpStatusCode.Forbidden, httpContext.Response.StatusCode);
        Assert.Equal(0, service.AddCalls);
    }

    [Fact]
    public async Task DeliveryRetry_RejectsMismatchedAuthModule()
    {
        var (controller, service, httpContext) = CreateDeliveryController("authmoduleid=999", isHost: false);

        var result = await controller.Retry(11, _moduleId);

        Assert.Null(result);
        Assert.Equal((int)System.Net.HttpStatusCode.Forbidden, httpContext.Response.StatusCode);
        Assert.Equal(0, service.RetryCalls);
    }

    [Fact]
    public async Task DeliveryRetry_AllowsAuthorizedModuleEntity()
    {
        var (controller, service, _) = CreateDeliveryController($"authmoduleid={_moduleId}", isHost: false);

        var result = await controller.Retry(11, _moduleId);

        Assert.NotNull(result);
        Assert.Equal(1, service.RetryCalls);
    }

    [Fact]
    public async Task DeliveryClear_RejectsMismatchedAuthModule()
    {
        var (controller, service, httpContext) = CreateDeliveryController("authmoduleid=999", isHost: false);

        var result = await controller.Clear(_moduleId);

        Assert.Equal(0, result);
        Assert.Equal((int)System.Net.HttpStatusCode.Forbidden, httpContext.Response.StatusCode);
        Assert.Equal(0, service.ClearCalls);
    }

    [Fact]
    public async Task DeliveryClear_AllowsAuthorizedModuleEntity()
    {
        var (controller, service, _) = CreateDeliveryController($"authmoduleid={_moduleId}", isHost: false);

        var result = await controller.Clear(_moduleId);

        Assert.Equal(3, result);
        Assert.Equal(1, service.ClearCalls);
    }

    private static (WebhookEndpointController Controller, StubEndpointService Service, DefaultHttpContext Context) CreateEndpointController(
        string query,
        bool isHost)
    {
        var context = CreateHttpContext(query, isHost);
        var accessor = new HttpContextAccessor { HttpContext = context };
        var service = new StubEndpointService();
        var controller = new WebhookEndpointController(service, new RecordingLogManager(), accessor)
        {
            ControllerContext = new ControllerContext { HttpContext = context }
        };

        return (controller, service, context);
    }

    private static (WebhookSubscriptionController Controller, StubSubscriptionService Service, DefaultHttpContext Context) CreateSubscriptionController(
        string query,
        bool isHost)
    {
        var context = CreateHttpContext(query, isHost);
        var accessor = new HttpContextAccessor { HttpContext = context };
        var service = new StubSubscriptionService();
        var controller = new WebhookSubscriptionController(service, new RecordingLogManager(), accessor)
        {
            ControllerContext = new ControllerContext { HttpContext = context }
        };

        return (controller, service, context);
    }

    private static (WebhookDeliveryController Controller, StubDeliveryService Service, DefaultHttpContext Context) CreateDeliveryController(
        string query,
        bool isHost)
    {
        var context = CreateHttpContext(query, isHost);
        var accessor = new HttpContextAccessor { HttpContext = context };
        var service = new StubDeliveryService();
        var controller = new WebhookDeliveryController(service, new RecordingLogManager(), accessor)
        {
            ControllerContext = new ControllerContext { HttpContext = context }
        };

        return (controller, service, context);
    }

    private static DefaultHttpContext CreateHttpContext(string query, bool isHost)
    {
        var context = new DefaultHttpContext();
        context.Request.QueryString = new QueryString(query.Length > 0 ? "?" + query : string.Empty);
        var identity = isHost
            ? new ClaimsIdentity(new[] { new Claim(ClaimTypes.Role, RoleNames.Host) }, "Test")
            : new ClaimsIdentity(new[] { new Claim(ClaimTypes.Name, "user") }, "Test");
        context.User = new ClaimsPrincipal(identity);
        return context;
    }

    private static WebhookEndpointEntity CreateEndpoint()
    {
        return new WebhookEndpointEntity
        {
            WebhookEndpointId = 1,
            Name = "CRM",
            Url = "https://example.com/hook",
            IsEnabled = true,
            TimeoutSeconds = 30
        };
    }

    private static WebhookSubscriptionEntity CreateSubscription()
    {
        return new WebhookSubscriptionEntity
        {
            WebhookSubscriptionId = 1,
            WebhookEndpointId = 1,
            EventType = "contact.created",
            IsEnabled = true
        };
    }

    private sealed class StubEndpointService : IWebhookEndpointService
    {
        public int AddCalls { get; private set; }

        public int RotateCalls { get; private set; }

        public Task<List<WebhookEndpointEntity>> GetEndpointsAsync(int moduleId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new List<WebhookEndpointEntity>());

        public Task<WebhookEndpointEntity> GetEndpointAsync(int webhookEndpointId, int moduleId, CancellationToken cancellationToken = default) =>
            Task.FromResult<WebhookEndpointEntity>(null!);

        public Task<WebhookEndpointEntity> AddEndpointAsync(WebhookEndpointEntity endpoint, int moduleId, CancellationToken cancellationToken = default)
        {
            AddCalls++;
            return Task.FromResult(endpoint);
        }

        public Task<WebhookEndpointEntity> UpdateEndpointAsync(WebhookEndpointEntity endpoint, int moduleId, CancellationToken cancellationToken = default) =>
            Task.FromResult(endpoint);

        public Task DeleteEndpointAsync(int webhookEndpointId, int moduleId, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task<WebhookEndpointSecretResultEntity> RotateSecretAsync(int webhookEndpointId, int moduleId, CancellationToken cancellationToken = default)
        {
            RotateCalls++;
            return Task.FromResult(new WebhookEndpointSecretResultEntity { WebhookEndpointId = webhookEndpointId, Secret = "secret" });
        }

        public Task<StudioElf.Module.WebhookHub.Models.WebhookEndpointTestResult> TestEndpointAsync(int webhookEndpointId, int moduleId, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new StudioElf.Module.WebhookHub.Models.WebhookEndpointTestResult { Succeeded = true });
        }
    }

    private sealed class StubSubscriptionService : IWebhookSubscriptionService
    {
        public int AddCalls { get; private set; }

        public Task<List<WebhookSubscriptionEntity>> GetSubscriptionsAsync(int moduleId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new List<WebhookSubscriptionEntity>());

        public Task<WebhookSubscriptionEntity> GetSubscriptionAsync(int webhookSubscriptionId, int moduleId, CancellationToken cancellationToken = default) =>
            Task.FromResult<WebhookSubscriptionEntity>(null!);

        public Task<List<string>> GetRegisteredEventTypesAsync(int moduleId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new List<string>());

        public Task<List<StudioElf.Module.WebhookHub.Models.WebhookEventTypeInfo>> GetEventTypesAsync(int moduleId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new List<StudioElf.Module.WebhookHub.Models.WebhookEventTypeInfo>());

        public Task<WebhookSubscriptionEntity> AddSubscriptionAsync(WebhookSubscriptionEntity subscription, int moduleId, CancellationToken cancellationToken = default)
        {
            AddCalls++;
            return Task.FromResult(subscription);
        }

        public Task<WebhookSubscriptionEntity> UpdateSubscriptionAsync(WebhookSubscriptionEntity subscription, int moduleId, CancellationToken cancellationToken = default) =>
            Task.FromResult(subscription);

        public Task DeleteSubscriptionAsync(int webhookSubscriptionId, int moduleId, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }

    private sealed class StubDeliveryService : IWebhookDeliveryService
    {
        public int RetryCalls { get; private set; }

        public int ClearCalls { get; private set; }

        public Task<List<WebhookDeliveryEntity>> GetDeliveriesAsync(int moduleId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new List<WebhookDeliveryEntity>());

        public Task<List<WebhookDeliveryAttemptEntity>> GetAttemptsAsync(int webhookDeliveryId, int moduleId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new List<WebhookDeliveryAttemptEntity>());

        public Task<WebhookDeliveryEntity> RetryDeliveryAsync(int webhookDeliveryId, int moduleId, CancellationToken cancellationToken = default)
        {
            RetryCalls++;
            return Task.FromResult(new WebhookDeliveryEntity { WebhookDeliveryId = webhookDeliveryId });
        }

        public Task<int> ClearDeliveriesAsync(int moduleId, CancellationToken cancellationToken = default)
        {
            ClearCalls++;
            return Task.FromResult(3);
        }
    }
}
