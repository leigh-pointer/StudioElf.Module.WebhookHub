using System;
using System.Collections.Generic;
using System.Linq;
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
using StudioElf.Module.WebhookHub.Repository;
using WebhookEventEntity = StudioElf.Module.WebhookHub.Models.WebhookEvent;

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

    public Task<WebhookEventEntity> AddEventAsync(
        WebhookEventEntity webhookEvent,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        webhookEvent.WebhookEventId = ++_nextId;
        Events.Add(webhookEvent);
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
