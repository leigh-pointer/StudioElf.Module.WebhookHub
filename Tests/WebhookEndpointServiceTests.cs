using System;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Oqtane.Models;
using StudioElf.Module.WebhookHub.Delivery;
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
        Assert.Contains(log.Entries, entry => entry.Message.Contains("Security Validation Failed"));
    }

    [Fact]
    public async Task AddEndpointAsync_RejectsDisallowedPort()
    {
        var (service, endpoints, log) = CreateService();
        var endpoint = CreateEndpoint();
        endpoint.Url = "https://example.com:8443/hook";

        Assert.Null(await service.AddEndpointAsync(endpoint, _moduleId));
        Assert.Empty(endpoints.Endpoints);
        Assert.Contains(log.Entries, entry => entry.Message.Contains("Security Validation Failed"));
    }

    [Fact]
    public async Task RotateSecretAsync_GeneratesProtectedOneTimeSecret()
    {
        var (service, endpoints, log) = CreateService();
        var existing = await endpoints.AddEndpointAsync(CreateEndpoint());

        var result = await service.RotateSecretAsync(existing.WebhookEndpointId, _moduleId);

        Assert.NotNull(result);
        Assert.Equal(existing.WebhookEndpointId, result!.WebhookEndpointId);
        Assert.Equal(64, result.Secret.Length);
        Assert.True(existing.HasSecret);
        Assert.NotEqual(result.Secret, existing.ProtectedSecret);
        Assert.Equal(result.Secret, new FakeSecretProtector().Unprotect(existing.ProtectedSecret));
        Assert.DoesNotContain(log.Entries, entry => entry.Message.Contains(result.Secret));
        Assert.Contains(log.Entries, entry => entry.Message.Contains("Generated"));
    }

    [Fact]
    public async Task RotateSecretAsync_ReplacesPreviousSecretAndAuditsRotation()
    {
        var (service, endpoints, log) = CreateService();
        var existing = await endpoints.AddEndpointAsync(CreateEndpoint());
        var first = await service.RotateSecretAsync(existing.WebhookEndpointId, _moduleId);

        var second = await service.RotateSecretAsync(existing.WebhookEndpointId, _moduleId);

        Assert.NotNull(first);
        Assert.NotNull(second);
        Assert.NotEqual(first!.Secret, second!.Secret);
        Assert.Equal(second.Secret, new FakeSecretProtector().Unprotect(existing.ProtectedSecret));
        Assert.DoesNotContain(log.Entries, entry => entry.Message.Contains(second.Secret));
        Assert.Contains(log.Entries, entry => entry.Message.Contains("Rotated"));
    }

    [Fact]
    public async Task RotateSecretAsync_RequiresManageSecurityPermission()
    {
        var (service, endpoints, _) = CreateService(authorized: false, configurePermissions: permissions =>
        {
            permissions.Permissions["ManageSecurity"] = false;
            permissions.Permissions["Edit"] = false;
            permissions.Permissions["View"] = true;
        });
        var existing = await endpoints.AddEndpointAsync(CreateEndpoint());

        Assert.Null(await service.RotateSecretAsync(existing.WebhookEndpointId, _moduleId));
        Assert.False(existing.HasSecret);
    }

    [Fact]
    public async Task RotateSecretAsync_AllowsManageSecurityWithoutEdit()
    {
        var (service, endpoints, _) = CreateService(authorized: false, configurePermissions: permissions =>
        {
            permissions.Permissions["ManageSecurity"] = true;
            permissions.Permissions["Edit"] = false;
        });
        var existing = await endpoints.AddEndpointAsync(CreateEndpoint());

        var result = await service.RotateSecretAsync(existing.WebhookEndpointId, _moduleId);

        Assert.NotNull(result);
        Assert.True(existing.HasSecret);
    }

    [Fact]
    public async Task ManageEndpointsPermission_AllowsManagementWithoutEdit()
    {
        var (service, endpoints, _) = CreateService(authorized: false, configurePermissions: permissions =>
        {
            permissions.Permissions["ManageEndpoints"] = true;
            permissions.Permissions["ManageSecurity"] = false;
            permissions.Permissions["Edit"] = false;
        });

        var added = await service.AddEndpointAsync(CreateEndpoint(), _moduleId);

        Assert.NotNull(added);
        Assert.Single(endpoints.Endpoints);
        var existing = endpoints.Endpoints[0];
        Assert.Null(await service.RotateSecretAsync(existing.WebhookEndpointId, _moduleId));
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

    [Fact]
    public async Task TestEndpointAsync_SendsSignedDiagnosticRequest()
    {
        var handler = RecordingHttpMessageHandler.Respond(HttpStatusCode.OK);
        var (service, endpoints, log) = CreateService(handler: handler);
        var existing = await endpoints.AddEndpointAsync(CreateEndpoint());
        existing.ProtectedSecret = TestSigningSecret.Protected;

        var result = await service.TestEndpointAsync(existing.WebhookEndpointId, _moduleId);

        Assert.NotNull(result);
        Assert.True(result.Succeeded);
        Assert.Equal(200, result!.StatusCode);
        Assert.Equal("Endpoint test request succeeded.", result.Message);

        var request = Assert.Single(handler.Requests);
        Assert.Equal(new Uri(existing.Url), request.RequestUri);
        Assert.Equal("application/json", request.ContentType);

        using var document = JsonDocument.Parse(request.Body);
        Assert.Equal(WebhookDiagnosticTest.EventType, document.RootElement.GetProperty("eventType").GetString());
        Assert.True(document.RootElement.GetProperty("payload").GetProperty("test").GetBoolean());

        var eventId = document.RootElement.GetProperty("eventId").GetGuid();
        Assert.Equal(eventId.ToString(), request.Headers[WebhookSignature.EventIdHeader]);

        var timestamp = long.Parse(request.Headers[WebhookSignature.TimestampHeader]);
        Assert.Equal(
            WebhookSignature.CreateSignatureHeader(Encoding.UTF8.GetBytes(request.Body), TestSigningSecret.Secret, timestamp),
            request.Headers[WebhookSignature.SignatureHeader]);

        Assert.Contains(log.Entries, entry => entry.Message.Contains("Webhook Endpoint Test Succeeded"));
    }

    [Fact]
    public async Task TestEndpointAsync_HttpFailureReturnsSanitisedFailure()
    {
        var handler = RecordingHttpMessageHandler.Respond(HttpStatusCode.InternalServerError);
        var (service, endpoints, log) = CreateService(handler: handler);
        var existing = await endpoints.AddEndpointAsync(CreateEndpoint());
        existing.ProtectedSecret = TestSigningSecret.Protected;

        var result = await service.TestEndpointAsync(existing.WebhookEndpointId, _moduleId);

        Assert.NotNull(result);
        Assert.False(result!.Succeeded);
        Assert.Equal(500, result.StatusCode);
        Assert.Equal(WebhookFailureCategories.HttpStatus, result.FailureCategory);
        Assert.Equal("HTTP status 500.", result.Message);
        Assert.Contains(log.Entries, entry => entry.Message.Contains("Webhook Endpoint Test Failed"));
    }

    [Fact]
    public async Task TestEndpointAsync_DestinationPolicyFailureDoesNotSendRequest()
    {
        var handler = RecordingHttpMessageHandler.Respond(HttpStatusCode.OK);
        var (service, endpoints, _) = CreateService(
            handler: handler,
            destinationValidator: new FakeDestinationValidator { Allow = false });
        var existing = await endpoints.AddEndpointAsync(CreateEndpoint());
        existing.ProtectedSecret = TestSigningSecret.Protected;

        var result = await service.TestEndpointAsync(existing.WebhookEndpointId, _moduleId);

        Assert.NotNull(result);
        Assert.False(result!.Succeeded);
        Assert.Equal(WebhookFailureCategories.Security, result.FailureCategory);
        Assert.StartsWith("Destination rejected", result.Message, StringComparison.Ordinal);
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task TestEndpointAsync_MissingOrCorruptSecretDoesNotSendRequest()
    {
        var handler = RecordingHttpMessageHandler.Respond(HttpStatusCode.OK);
        var (service, endpoints, log) = CreateService(handler: handler);
        var existing = await endpoints.AddEndpointAsync(CreateEndpoint());

        existing.ProtectedSecret = null;
        var missing = await service.TestEndpointAsync(existing.WebhookEndpointId, _moduleId);
        Assert.False(missing!.Succeeded);
        Assert.Equal(WebhookFailureCategories.Configuration, missing.FailureCategory);
        Assert.Equal("Endpoint secret is not configured.", missing.Message);

        existing.ProtectedSecret = "corrupt-protected-value";
        var corrupt = await service.TestEndpointAsync(existing.WebhookEndpointId, _moduleId);
        Assert.False(corrupt!.Succeeded);
        Assert.Equal(WebhookFailureCategories.Security, corrupt.FailureCategory);
        Assert.Equal("Endpoint secret could not be decrypted.", corrupt.Message);
        Assert.DoesNotContain("corrupt-protected-value", corrupt.Message);
        Assert.Empty(handler.Requests);
        Assert.DoesNotContain(log.Entries, entry => entry.Message.Contains("corrupt-protected-value"));
    }

    [Fact]
    public async Task TestEndpointAsync_TimeoutReturnsTimeoutCategory()
    {
        var handler = new RecordingHttpMessageHandler(async (request, cancellationToken) =>
        {
            await Task.Delay(TimeSpan.FromSeconds(5), cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK);
        });

        var (service, endpoints, _) = CreateService(handler: handler);
        var existing = await endpoints.AddEndpointAsync(CreateEndpoint());
        existing.ProtectedSecret = TestSigningSecret.Protected;
        existing.TimeoutSeconds = 1;

        var result = await service.TestEndpointAsync(existing.WebhookEndpointId, _moduleId);

        Assert.NotNull(result);
        Assert.False(result!.Succeeded);
        Assert.Equal(WebhookFailureCategories.Timeout, result.FailureCategory);
        Assert.Equal("Request timed out.", result.Message);
    }

    [Fact]
    public async Task TestEndpointAsync_RequiresManageEndpointsAndSiteOwnership()
    {
        var handler = RecordingHttpMessageHandler.Respond(HttpStatusCode.OK);
        var (service, endpoints, _) = CreateService(authorized: false, configurePermissions: permissions =>
        {
            permissions.Permissions["View"] = true;
            permissions.Permissions["Edit"] = false;
            permissions.Permissions["ManageEndpoints"] = false;
        }, handler: handler);
        var existing = await endpoints.AddEndpointAsync(CreateEndpoint());
        existing.ProtectedSecret = TestSigningSecret.Protected;

        Assert.Null(await service.TestEndpointAsync(existing.WebhookEndpointId, _moduleId));

        var (authorizedService, authorizedEndpoints, _) = CreateService(handler: handler);
        var otherSite = CreateEndpoint();
        otherSite.SiteId = _siteId + 1;
        otherSite.ProtectedSecret = TestSigningSecret.Protected;
        await authorizedEndpoints.AddEndpointAsync(otherSite);
        Assert.Null(await authorizedService.TestEndpointAsync(otherSite.WebhookEndpointId, _moduleId));
        Assert.Empty(handler.Requests);
    }

    private static readonly DateTimeOffset _now = new(2026, 12, 22, 12, 0, 0, TimeSpan.Zero);

    private static (WebhookEndpointService Service, FakeWebhookEndpointRepository Endpoints, RecordingLogManager Log) CreateService(
        bool authorized = true,
        Action<FakeUserPermissions>? configurePermissions = null,
        RecordingHttpMessageHandler? handler = null,
        IWebhookDestinationValidator? destinationValidator = null)
    {
        var endpoints = new FakeWebhookEndpointRepository();
        var log = new RecordingLogManager();
        var permissions = new FakeUserPermissions { Authorized = authorized };
        configurePermissions?.Invoke(permissions);

        var transport = new WebhookHttpTransport(
            new FakeHttpClientFactory { Handler = handler ?? RecordingHttpMessageHandler.Respond(HttpStatusCode.OK) },
            new FakeDestinationValidator(),
            new FixedTimeProvider(_now));

        var service = new WebhookEndpointService(
            endpoints,
            destinationValidator ?? new WebhookDestinationValidator(),
            new FakeSecretProtector(),
            transport,
            permissions,
            new FakeTenantManager { Alias = new Alias { AliasId = 1, TenantId = 1, SiteId = _siteId } },
            log,
            TestHttpContext.CreateAccessor(),
            new FixedTimeProvider(_now));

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
