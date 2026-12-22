using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Oqtane.Infrastructure;
using Oqtane.Models;
using Oqtane.Repository;
using StudioElf.Module.WebhookHub.Delivery;

namespace StudioElf.Module.WebhookHub.Tests;

public class WebhookDeliveryWorkerTests
{
    private sealed class RecordingDeliveryProcessor : IWebhookDeliveryProcessor
    {
        private readonly ITenantManager _tenantManager;

        public RecordingDeliveryProcessor(ITenantManager tenantManager)
        {
            _tenantManager = tenantManager;
        }

        public List<int> TenantIds { get; } = new();

        public Func<int, int> Handler { get; set; } = _ => 1;

        public Task<int> ProcessBatchAsync(int batchSize, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var tenantId = _tenantManager.GetTenantId();
            TenantIds.Add(tenantId);
            return Task.FromResult(Handler(tenantId));
        }
    }

    private sealed class FlakyTenantRepository : ITenantRepository
    {
        private readonly FakeTenantRepository _inner;
        private int _failuresRemaining;

        public FlakyTenantRepository(FakeTenantRepository inner, int failures)
        {
            _inner = inner;
            _failuresRemaining = failures;
        }

        public int GetTenantsCalls { get; private set; }

        public IEnumerable<Tenant> GetTenants()
        {
            GetTenantsCalls++;

            if (_failuresRemaining > 0)
            {
                _failuresRemaining--;
                throw new InvalidOperationException("tenant lookup failed");
            }

            return _inner.GetTenants();
        }

        public Tenant AddTenant(Tenant tenant) => _inner.AddTenant(tenant);

        public Tenant UpdateTenant(Tenant tenant) => _inner.UpdateTenant(tenant);

        public Tenant GetTenant(int tenantId) => _inner.GetTenant(tenantId);

        public void DeleteTenant(int tenantId) => _inner.DeleteTenant(tenantId);
    }

    [Fact]
    public async Task ProcessCycleAsync_ProcessesEveryTenant()
    {
        var context = CreateWorker();

        var processed = await context.Worker.ProcessCycleAsync();

        Assert.Equal(2, processed);
        Assert.Equal(new[] { 1, 2 }, context.Processor.TenantIds);
    }

    [Fact]
    public async Task ProcessCycleAsync_ContinuesAfterTenantFailure()
    {
        var context = CreateWorker();
        context.Processor.Handler = tenantId =>
            tenantId == 1 ? throw new InvalidOperationException("tenant one failed") : 2;

        var processed = await context.Worker.ProcessCycleAsync();

        Assert.Equal(2, processed);
        Assert.Equal(new[] { 1, 2 }, context.Processor.TenantIds);
        Assert.Contains(context.Log.Entries, entry => entry.Message.Contains("failed for tenant"));
    }

    [Fact]
    public async Task ProcessCycleAsync_CancelledTokenThrows()
    {
        var context = CreateWorker();
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => context.Worker.ProcessCycleAsync(cancellation.Token));
    }

    [Fact]
    public async Task ExecuteAsync_RunsCyclesAndStopsOnCancellation()
    {
        var firstCycle = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var context = CreateWorker(options: new WebhookDeliveryWorkerOptions
        {
            BatchSize = 5,
            PollIntervalSeconds = 1,
            LeaseDurationSeconds = 60
        });

        context.Processor.Handler = _ =>
        {
            firstCycle.TrySetResult(true);
            return 0;
        };

        await context.Worker.StartAsync(CancellationToken.None);
        await firstCycle.Task.WaitAsync(TimeSpan.FromSeconds(5));

        await context.Worker.StopAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(5));

        Assert.True(context.Worker.ExecuteTask!.IsCompleted);
        Assert.NotEmpty(context.Processor.TenantIds);
    }

    [Fact]
    public async Task ExecuteAsync_SurvivesUnexpectedExceptionAndContinues()
    {
        var recovered = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var innerRepository = CreateTenantRepository();
        var flakyRepository = new FlakyTenantRepository(innerRepository, 1);
        var context = CreateWorker(tenantRepository: flakyRepository, options: new WebhookDeliveryWorkerOptions
        {
            BatchSize = 5,
            PollIntervalSeconds = 0,
            LeaseDurationSeconds = 60
        });

        context.Processor.Handler = _ =>
        {
            recovered.TrySetResult(true);
            return 0;
        };

        await context.Worker.StartAsync(CancellationToken.None);
        await recovered.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await context.Worker.StopAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(5));

        Assert.True(flakyRepository.GetTenantsCalls >= 2);
        Assert.Contains(context.Log.Entries, entry => entry.Message.Contains("cycle failed"));
    }

    [Fact]
    public async Task ProcessCycleAsync_NoTenantsReturnsZero()
    {
        var emptyRepository = new FakeTenantRepository();
        var context = CreateWorker(tenantRepository: emptyRepository);

        Assert.Equal(0, await context.Worker.ProcessCycleAsync());
        Assert.Empty(context.Processor.TenantIds);
    }

    private static FakeTenantRepository CreateTenantRepository()
    {
        var repository = new FakeTenantRepository();
        repository.Tenants.Add(new Tenant { TenantId = 1, Name = "Tenant One" });
        repository.Tenants.Add(new Tenant { TenantId = 2, Name = "Tenant Two" });
        return repository;
    }

    private static WorkerContext CreateWorker(
        ITenantRepository? tenantRepository = null,
        WebhookDeliveryWorkerOptions? options = null,
        TimeProvider? timeProvider = null)
    {
        var tenantManager = new FakeTenantManager();
        var log = new RecordingLogManager();
        var processor = new RecordingDeliveryProcessor(tenantManager);
        var workerOptions = options ?? new WebhookDeliveryWorkerOptions
        {
            BatchSize = 5,
            PollIntervalSeconds = 0,
            LeaseDurationSeconds = 60
        };

        var services = new ServiceCollection();
        services.AddSingleton<ITenantRepository>(tenantRepository ?? CreateTenantRepository());
        services.AddSingleton<ITenantManager>(tenantManager);
        services.AddSingleton<IWebhookDeliveryProcessor>(processor);
        services.AddSingleton<ILogManager>(log);
        services.AddSingleton(workerOptions);
        services.AddSingleton(timeProvider ?? TimeProvider.System);

        var provider = services.BuildServiceProvider();
        var worker = new WebhookDeliveryWorker(
            provider.GetRequiredService<IServiceScopeFactory>(),
            log,
            workerOptions,
            provider.GetRequiredService<TimeProvider>());

        return new WorkerContext(provider, worker, processor, log);
    }

    private sealed class WorkerContext
    {
        public WorkerContext(
            ServiceProvider provider,
            WebhookDeliveryWorker worker,
            RecordingDeliveryProcessor processor,
            RecordingLogManager log)
        {
            Provider = provider;
            Worker = worker;
            Processor = processor;
            Log = log;
        }

        public ServiceProvider Provider { get; }

        public WebhookDeliveryWorker Worker { get; }

        public RecordingDeliveryProcessor Processor { get; }

        public RecordingLogManager Log { get; }
    }
}
