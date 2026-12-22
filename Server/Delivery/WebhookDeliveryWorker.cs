using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Oqtane.Enums;
using Oqtane.Infrastructure;
using Oqtane.Repository;
using Oqtane.Shared;

namespace StudioElf.Module.WebhookHub.Delivery
{
    /// <summary>
    /// Hosted background worker that polls for eligible deliveries and processes them.
    /// </summary>
    public sealed class WebhookDeliveryWorker : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly WebhookDeliveryWorkerOptions _options;
        private readonly TimeProvider _timeProvider;

        public WebhookDeliveryWorker(
            IServiceScopeFactory scopeFactory,
            WebhookDeliveryWorkerOptions options,
            TimeProvider timeProvider)
        {
            _scopeFactory = scopeFactory;
            _options = options;
            _timeProvider = timeProvider;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            await Task.Yield();

            while (!stoppingToken.IsCancellationRequested)
            {
                var processed = 0;

                try
                {
                    processed = await ProcessCycleAsync(stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception exception)
                {
                    LogCycleFailure(exception);
                }

                if (stoppingToken.IsCancellationRequested)
                {
                    break;
                }

                var batchSize = Math.Max(1, _options.BatchSize);
                if (processed < batchSize && _options.PollIntervalSeconds > 0)
                {
                    try
                    {
                        await Task.Delay(
                            TimeSpan.FromSeconds(_options.PollIntervalSeconds),
                            _timeProvider,
                            stoppingToken);
                    }
                    catch (OperationCanceledException)
                    {
                        break;
                    }
                }
            }
        }

        /// <summary>
        /// Runs one processing cycle across all tenants. Public for deterministic tests.
        /// </summary>
        public async Task<int> ProcessCycleAsync(CancellationToken cancellationToken = default)
        {
            using var scope = _scopeFactory.CreateScope();
            var tenantRepository = scope.ServiceProvider.GetRequiredService<ITenantRepository>();
            var tenantManager = scope.ServiceProvider.GetRequiredService<ITenantManager>();
            var processor = scope.ServiceProvider.GetRequiredService<IWebhookDeliveryProcessor>();
            var logger = scope.ServiceProvider.GetRequiredService<ILogManager>();

            var batchSize = Math.Max(1, _options.BatchSize);
            var totalProcessed = 0;

            foreach (var tenant in tenantRepository.GetTenants())
            {
                cancellationToken.ThrowIfCancellationRequested();

                try
                {
                    tenantManager.SetTenant(tenant.TenantId);
                    totalProcessed += await processor.ProcessBatchAsync(batchSize, cancellationToken);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception exception)
                {
                    logger.Log(
                        LogLevel.Error,
                        this,
                        LogFunction.Other,
                        exception,
                        "Webhook delivery worker failed for tenant {TenantId}",
                        tenant.TenantId);
                }
            }

            return totalProcessed;
        }

        private void LogCycleFailure(Exception exception)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var logger = scope.ServiceProvider.GetRequiredService<ILogManager>();
                logger.Log(
                    LogLevel.Error,
                    this,
                    LogFunction.Other,
                    exception,
                    "Webhook delivery worker cycle failed");
            }
            catch
            {
                // Logging must never terminate the background worker loop.
            }
        }
    }
}
