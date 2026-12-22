using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Oqtane.Database.Sqlite;
using Oqtane.Enums;
using Oqtane.Infrastructure;
using Oqtane.Models;
using Oqtane.Repository;
using Oqtane.Security;
using StudioElf.Module.WebhookHub.Delivery;
using StudioElf.Module.WebhookHub.Events;
using StudioElf.Module.WebhookHub.Repository;
using StudioElf.Module.WebhookHub.Security;
using StudioElf.Module.WebhookHub.Services;
using WebhookDeliveryEntity = StudioElf.Module.WebhookHub.Models.WebhookDelivery;
using WebhookEndpointEntity = StudioElf.Module.WebhookHub.Models.WebhookEndpoint;
using WebhookEventEntity = StudioElf.Module.WebhookHub.Models.WebhookEvent;
using WebhookSubscriptionEntity = StudioElf.Module.WebhookHub.Models.WebhookSubscription;

namespace StudioElf.Module.WebhookHub.Tests;

internal sealed class FixedTimeProvider : TimeProvider
{
    private readonly DateTimeOffset _utcNow;

    public FixedTimeProvider(DateTimeOffset utcNow)
    {
        _utcNow = utcNow;
    }

    public override DateTimeOffset GetUtcNow() => _utcNow;
}

internal sealed class MutableTimeProvider : TimeProvider
{
    public DateTimeOffset UtcNow { get; set; }

    public MutableTimeProvider(DateTimeOffset utcNow)
    {
        UtcNow = utcNow;
    }

    public override DateTimeOffset GetUtcNow() => UtcNow;
}

internal sealed class FakeTenantManager : ITenantManager
{
    public Alias? Alias { get; set; }

    public Alias GetAlias() => Alias!;

    public Tenant GetTenant() => null!;

    public int GetTenantId() => Alias?.TenantId ?? -1;

    public void SetAlias(Alias alias) => Alias = alias;

    public void SetAlias(int tenantId, int siteId) =>
        Alias = new Alias { AliasId = -1, TenantId = tenantId, SiteId = siteId };

    public void SetTenant(int tenantId) =>
        Alias = new Alias { AliasId = -1, TenantId = tenantId, SiteId = -1 };
}

internal sealed class RecordingLogManager : ILogManager
{
    public List<LogEntry> Entries { get; } = new();

    public void Log(Oqtane.Shared.LogLevel level, object @class, LogFunction function, string message, params object[] args) =>
        Entries.Add(new LogEntry(level, message, null));

    public void Log(Oqtane.Shared.LogLevel level, object @class, LogFunction function, Exception exception, string message, params object[] args) =>
        Entries.Add(new LogEntry(level, message, exception));

    public void Log(int siteId, Oqtane.Shared.LogLevel level, object @class, LogFunction function, string message, params object[] args) =>
        Entries.Add(new LogEntry(level, message, null));

    public void Log(int siteId, Oqtane.Shared.LogLevel level, object @class, LogFunction function, Exception exception, string message, params object[] args) =>
        Entries.Add(new LogEntry(level, message, exception));

    public void Log(Log log)
    {
    }

    public sealed record LogEntry(Oqtane.Shared.LogLevel Level, string Message, Exception? Exception);
}

internal sealed class FakeWebhookEventRepository : IWebhookEventRepository
{
    private int _nextId;

    public List<WebhookEventEntity> Events { get; } = new();

    public List<WebhookDeliveryEntity> Deliveries { get; } = new();

    public Exception? PersistException { get; set; }

    public Task<WebhookEventEntity> AddEventAsync(
        WebhookEventEntity webhookEvent,
        CancellationToken cancellationToken = default)
    {
        return AddEventWithDeliveriesAsync(webhookEvent, Array.Empty<WebhookDeliveryEntity>(), cancellationToken);
    }

    public Task<WebhookEventEntity> AddEventWithDeliveriesAsync(
        WebhookEventEntity webhookEvent,
        IEnumerable<WebhookDeliveryEntity> deliveries,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (PersistException != null)
        {
            throw PersistException;
        }

        webhookEvent.WebhookEventId = ++_nextId;
        Events.Add(webhookEvent);
        Deliveries.AddRange(deliveries);
        return Task.FromResult(webhookEvent);
    }

    public Task<WebhookEventEntity> GetEventAsync(
        Guid eventId,
        int siteId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(Events.FirstOrDefault(item => item.EventId == eventId && item.SiteId == siteId)!);

    public Task<IEnumerable<WebhookEventEntity>> GetEventsAsync(
        int siteId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IEnumerable<WebhookEventEntity>>(
            Events.Where(item => item.SiteId == siteId)
                .OrderByDescending(item => item.WebhookEventId)
                .ToList());
}

internal sealed class FakeWebhookEndpointRepository : IWebhookEndpointRepository
{
    private int _nextId;

    public List<WebhookEndpointEntity> Endpoints { get; } = new();

    public Task<IEnumerable<WebhookEndpointEntity>> GetEndpointsAsync(
        int siteId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IEnumerable<WebhookEndpointEntity>>(
            Endpoints.Where(item => item.SiteId == siteId).OrderBy(item => item.Name).ToList());

    public Task<WebhookEndpointEntity> GetEndpointAsync(
        int webhookEndpointId,
        int siteId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(Endpoints.FirstOrDefault(
            item => item.WebhookEndpointId == webhookEndpointId && item.SiteId == siteId)!);

    public Task<WebhookEndpointEntity> AddEndpointAsync(
        WebhookEndpointEntity endpoint,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        endpoint.WebhookEndpointId = ++_nextId;
        Endpoints.Add(endpoint);
        return Task.FromResult(endpoint);
    }

    public Task<WebhookEndpointEntity> UpdateEndpointAsync(
        WebhookEndpointEntity endpoint,
        CancellationToken cancellationToken = default)
    {
        var index = Endpoints.FindIndex(item => item.WebhookEndpointId == endpoint.WebhookEndpointId);
        if (index >= 0)
        {
            Endpoints[index] = endpoint;
        }

        return Task.FromResult(endpoint);
    }

    public Task DeleteEndpointAsync(
        int webhookEndpointId,
        int siteId,
        CancellationToken cancellationToken = default)
    {
        Endpoints.RemoveAll(item => item.WebhookEndpointId == webhookEndpointId && item.SiteId == siteId);
        return Task.CompletedTask;
    }
}

internal sealed class FakeWebhookSubscriptionRepository : IWebhookSubscriptionRepository
{
    private int _nextId;

    public List<WebhookSubscriptionEntity> Subscriptions { get; } = new();

    public Task<IEnumerable<WebhookSubscriptionEntity>> GetSubscriptionsAsync(
        int siteId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IEnumerable<WebhookSubscriptionEntity>>(
            Subscriptions.Where(item => item.SiteId == siteId).OrderBy(item => item.EventType).ToList());

    public Task<WebhookSubscriptionEntity> GetSubscriptionAsync(
        int webhookSubscriptionId,
        int siteId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(Subscriptions.FirstOrDefault(
            item => item.WebhookSubscriptionId == webhookSubscriptionId && item.SiteId == siteId)!);

    public Task<IEnumerable<WebhookSubscriptionEntity>> GetEnabledSubscriptionsAsync(
        int siteId,
        string eventType,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IEnumerable<WebhookSubscriptionEntity>>(
            Subscriptions.Where(item =>
                    item.SiteId == siteId
                    && item.EventType == eventType
                    && item.IsEnabled)
                .OrderBy(item => item.WebhookSubscriptionId)
                .ToList());

    public Task<WebhookSubscriptionEntity> AddSubscriptionAsync(
        WebhookSubscriptionEntity subscription,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        subscription.WebhookSubscriptionId = ++_nextId;
        Subscriptions.Add(subscription);
        return Task.FromResult(subscription);
    }

    public Task<WebhookSubscriptionEntity> UpdateSubscriptionAsync(
        WebhookSubscriptionEntity subscription,
        CancellationToken cancellationToken = default)
    {
        var index = Subscriptions.FindIndex(item => item.WebhookSubscriptionId == subscription.WebhookSubscriptionId);
        if (index >= 0)
        {
            Subscriptions[index] = subscription;
        }

        return Task.FromResult(subscription);
    }

    public Task DeleteSubscriptionAsync(
        int webhookSubscriptionId,
        int siteId,
        CancellationToken cancellationToken = default)
    {
        Subscriptions.RemoveAll(item => item.WebhookSubscriptionId == webhookSubscriptionId && item.SiteId == siteId);
        return Task.CompletedTask;
    }
}

internal sealed class FakeSubscriptionMatcher : IWebhookSubscriptionMatcher
{
    public List<WebhookDeliveryEntity> Deliveries { get; } = new();

    public Task<IReadOnlyCollection<WebhookDeliveryEntity>> MatchAsync(
        WebhookEventEnvelope envelope,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyCollection<WebhookDeliveryEntity>>(Deliveries);
}

internal sealed class FakeUserPermissions : IUserPermissions
{
    public bool Authorized { get; set; } = true;

    public Dictionary<string, bool> Permissions { get; } = new(StringComparer.OrdinalIgnoreCase);

    private bool Check(string permissionName)
    {
        if (permissionName != null && Permissions.TryGetValue(permissionName, out var allowed))
        {
            return allowed;
        }

        return Authorized;
    }

    public bool IsAuthorized(ClaimsPrincipal user, int siteId, string entityName, int entityId, string permissionName, string roles) => Check(permissionName);

    public bool IsAuthorized(ClaimsPrincipal user, int siteId, string entityName, int entityId, string permissionName) => Check(permissionName);

    public bool IsAuthorized(ClaimsPrincipal user, string permissionName, List<Permission> permissions) => Authorized;

    public bool IsAuthorized(ClaimsPrincipal user, string permissionName, string permissions) => Check(permissionName);

    public User GetUser(ClaimsPrincipal user) => new();

    public User GetUser() => new();

    public bool IsAuthorized(ClaimsPrincipal user, string entityName, int entityId, string permissionName) => Check(permissionName);
}

internal sealed class FakeSecretProtector : IWebhookSecretProtector
{
    public const string Prefix = "protected:";

    public static string ProtectStatic(string secret) => Prefix + secret;

    public string Protect(string secret) => Prefix + secret;

    public string Unprotect(string protectedSecret)
    {
        if (protectedSecret == null || !protectedSecret.StartsWith(Prefix, StringComparison.Ordinal))
        {
            throw new System.Security.Cryptography.CryptographicException("Key not found.");
        }

        return protectedSecret.Substring(Prefix.Length);
    }
}

internal static class TestHttpContext
{
    public static HttpContextAccessor CreateAccessor()
    {
        return new HttpContextAccessor
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity())
            }
        };
    }
}

internal sealed class TestDbContextDependencies : IDBContextDependencies
{
    public ITenantManager TenantManager { get; init; } = new FakeTenantManager();

    public IHttpContextAccessor Accessor { get; init; } = new HttpContextAccessor();

    public IConfigurationRoot Config { get; init; } = null!;
}

internal sealed class TestableWebhookHubContext : WebhookHubContext
{
    private readonly string _connectionString;

    public TestableWebhookHubContext(IDBContextDependencies dependencies, string connectionString)
        : base(dependencies)
    {
        _connectionString = connectionString;
    }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        ActiveDatabase = new SqliteDatabase();
        optionsBuilder.UseSqlite(_connectionString);
    }
}

internal sealed class TestDbContextFactory : IDbContextFactory<WebhookHubContext>
{
    private readonly IDBContextDependencies _dependencies;
    private readonly string _connectionString;

    public TestDbContextFactory(IDBContextDependencies dependencies, string connectionString)
    {
        _dependencies = dependencies;
        _connectionString = connectionString.StartsWith("Data Source=", StringComparison.OrdinalIgnoreCase)
            ? connectionString
            : $"Data Source={connectionString}";
    }

    public WebhookHubContext CreateDbContext() => new TestableWebhookHubContext(_dependencies, _connectionString);
}

internal sealed class FakeTenantRepository : ITenantRepository
{
    public List<Tenant> Tenants { get; } = new();

    public IEnumerable<Tenant> GetTenants() => Tenants;

    public Tenant AddTenant(Tenant tenant)
    {
        if (tenant.TenantId <= 0)
        {
            tenant.TenantId = Tenants.Count + 1;
        }

        Tenants.Add(tenant);
        return tenant;
    }

    public Tenant UpdateTenant(Tenant tenant)
    {
        var index = Tenants.FindIndex(item => item.TenantId == tenant.TenantId);
        if (index >= 0)
        {
            Tenants[index] = tenant;
        }

        return tenant;
    }

    public Tenant GetTenant(int tenantId) => Tenants.FirstOrDefault(item => item.TenantId == tenantId)!;

    public void DeleteTenant(int tenantId) => Tenants.RemoveAll(item => item.TenantId == tenantId);
}

internal sealed class FakeDestinationValidator : IWebhookDestinationValidator
{
    public bool Allow { get; set; } = true;

    public List<Uri> ValidatedUris { get; } = new();

    public void ValidatePolicy(string destinationUrl)
    {
        if (!Allow)
        {
            throw new WebhookDestinationException("Destination rejected.");
        }

        if (!Uri.TryCreate(destinationUrl, UriKind.Absolute, out var uri))
        {
            throw new WebhookDestinationException("Destination URL is invalid.");
        }

        ValidatedUris.Add(uri);
    }

    public Task ValidateAsync(Uri destination, CancellationToken cancellationToken = default)
    {
        ValidatedUris.Add(destination);

        if (!Allow)
        {
            throw new WebhookDestinationException("Destination rejected.");
        }

        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<System.Net.IPAddress>> ResolveAndValidateAsync(
        string host,
        CancellationToken cancellationToken = default)
    {
        if (!Allow)
        {
            throw new WebhookDestinationException("Destination rejected.");
        }

        return Task.FromResult<IReadOnlyList<System.Net.IPAddress>>(
            new[] { System.Net.IPAddress.Parse("93.184.216.34") });
    }

    public bool IsProhibited(System.Net.IPAddress address) => !Allow;
}

internal sealed class RecordedRequest
{
    public HttpMethod Method { get; init; } = HttpMethod.Get;

    public Uri RequestUri { get; init; } = null!;

    public Dictionary<string, string> Headers { get; init; } = new();

    public string ContentType { get; init; } = string.Empty;

    public string Body { get; init; } = string.Empty;
}

internal sealed class RecordingHttpMessageHandler : HttpMessageHandler
{
    private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> _responder;

    public RecordingHttpMessageHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responder)
    {
        _responder = responder;
    }

    public List<RecordedRequest> Requests { get; } = new();

    public static RecordingHttpMessageHandler Respond(HttpStatusCode statusCode)
    {
        return new RecordingHttpMessageHandler((request, cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(statusCode)));
    }

    public static RecordingHttpMessageHandler RespondSequence(params HttpStatusCode[] statusCodes)
    {
        var queue = new Queue<HttpStatusCode>(statusCodes);
        return new RecordingHttpMessageHandler((request, cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(queue.Dequeue())));
    }

    public static RecordingHttpMessageHandler Throw(Exception exception)
    {
        return new RecordingHttpMessageHandler((request, cancellationToken) => Task.FromException<HttpResponseMessage>(exception));
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var body = request.Content == null
            ? string.Empty
            : await request.Content.ReadAsStringAsync(cancellationToken);

        Requests.Add(new RecordedRequest
        {
            Method = request.Method,
            RequestUri = request.RequestUri!,
            Headers = request.Headers.ToDictionary(item => item.Key, item => string.Join(",", item.Value)),
            ContentType = request.Content?.Headers.ContentType?.ToString() ?? string.Empty,
            Body = body
        });

        return await _responder(request, cancellationToken);
    }
}

internal sealed class FakeHttpClientFactory : IHttpClientFactory
{
    public HttpMessageHandler Handler { get; set; } = RecordingHttpMessageHandler.Respond(HttpStatusCode.OK);

    public string? LastClientName { get; private set; }

    public HttpClient CreateClient(string name)
    {
        LastClientName = name;
        return new HttpClient(Handler, disposeHandler: false);
    }
}
