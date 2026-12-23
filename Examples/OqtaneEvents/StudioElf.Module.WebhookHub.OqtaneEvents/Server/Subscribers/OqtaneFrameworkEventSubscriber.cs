using System;
using System.Collections.Generic;
using System.Threading;
using Microsoft.Extensions.DependencyInjection;
using Oqtane.Enums;
using Oqtane.Infrastructure;
using Oqtane.Models;
using Oqtane.Shared;
using StudioElf.Module.WebhookHub.OqtaneEvents.Configuration;
using StudioElf.WebhookHub.Abstractions;

namespace StudioElf.Module.WebhookHub.OqtaneEvents.Subscribers
{
    /// <summary>
    /// Oqtane framework event subscriber that translates supported SyncEvent actions
    /// into Webhook Hub publishing requests.
    /// </summary>
    /// <remarks>
    /// Oqtane discovers and invokes this subscriber synchronously through
    /// EventDistributorHostedService. The callback resolves scoped services through
    /// IServiceScopeFactory, sets the originating tenant and site on a fresh scope and
    /// synchronously waits for capture to complete so the event is persisted before the
    /// framework operation returns. This adds persistence latency to the originating
    /// operation. The subscriber performs no direct database access and no HTTP requests.
    /// Capture can be narrowed by process-wide configuration; filtered events return
    /// before any service scope or Hub call is created.
    /// </remarks>
    public sealed class OqtaneFrameworkEventSubscriber : IEventSubscriber
    {
        private static readonly HashSet<string> _supportedActions = new(StringComparer.OrdinalIgnoreCase)
        {
            OqtaneFrameworkEventTypes.Create,
            OqtaneFrameworkEventTypes.Update,
            OqtaneFrameworkEventTypes.Delete,
            OqtaneFrameworkEventTypes.Login,
            OqtaneFrameworkEventTypes.Logout,
            OqtaneFrameworkEventTypes.Download
        };

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly OqtaneEventsOptions _options;

        public OqtaneFrameworkEventSubscriber(
            IServiceScopeFactory scopeFactory,
            OqtaneEventsOptions options)
        {
            ArgumentNullException.ThrowIfNull(scopeFactory);
            ArgumentNullException.ThrowIfNull(options);
            _scopeFactory = scopeFactory;
            _options = options;
        }

        public void EntityChanged(SyncEvent syncEvent)
        {
            if (!TryCreatePayload(syncEvent, out var payload))
            {
                return;
            }

            try
            {
                using var scope = _scopeFactory.CreateScope();
                var services = scope.ServiceProvider;
                var logger = services.GetService<ILogManager>();
                var tenantManager = services.GetRequiredService<ITenantManager>();

                // Isolated scope: setting the alias does not mutate the originating request context.
                tenantManager.SetAlias(new Alias
                {
                    AliasId = -1,
                    TenantId = payload.TenantId,
                    SiteId = payload.SiteId
                });

                var publisher = services.GetService<IWebhookEventPublisher>();
                if (publisher == null)
                {
                    logger?.Log(
                        LogLevel.Warning,
                        this,
                        LogFunction.Other,
                        "Webhook Hub publisher is not registered. Oqtane framework event was not published {EntityName} {EntityId} {Action}",
                        payload.EntityName,
                        payload.EntityId,
                        payload.Action);
                    return;
                }

                // Synchronous wait is deliberate: capture must complete before the subscriber returns.
                publisher.PublishAsync(payload, CancellationToken.None).GetAwaiter().GetResult();

                logger?.Log(
                    LogLevel.Information,
                    this,
                    LogFunction.Create,
                    "Oqtane framework event published {EntityName} {EntityId} {Action} {SiteId}",
                    payload.EntityName,
                    payload.EntityId,
                    payload.Action,
                    payload.SiteId);
            }
            catch (Exception exception)
            {
                TryLogFailure(payload, exception);
            }
        }

        private void TryLogFailure(OqtaneFrameworkEvent payload, Exception exception)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                scope.ServiceProvider.GetService<ILogManager>()?.Log(
                    LogLevel.Error,
                    this,
                    LogFunction.Other,
                    exception,
                    "Oqtane framework event could not be published {EntityName} {EntityId} {Action} {SiteId}",
                    payload.EntityName,
                    payload.EntityId,
                    payload.Action,
                    payload.SiteId);
            }
            catch
            {
                // Failure handling must never break the originating Oqtane operation.
            }
        }

        private bool TryCreatePayload(SyncEvent syncEvent, out OqtaneFrameworkEvent payload)
        {
            payload = null;

            if (syncEvent == null
                || !_options.Enabled
                || syncEvent.TenantId <= 0
                || syncEvent.SiteId <= 0
                || string.IsNullOrWhiteSpace(syncEvent.EntityName)
                || string.IsNullOrWhiteSpace(syncEvent.Action)
                || !_supportedActions.Contains(syncEvent.Action)
                || !_options.Allows(syncEvent.EntityName, syncEvent.Action))
            {
                return false;
            }

            payload = new OqtaneFrameworkEvent
            {
                TenantId = syncEvent.TenantId,
                SiteId = syncEvent.SiteId,
                EntityName = syncEvent.EntityName,
                EntityId = syncEvent.EntityId,
                Action = syncEvent.Action,
                OccurredUtc = EnsureUtc(syncEvent.ModifiedOn)
            };

            return true;
        }

        private static DateTime EnsureUtc(DateTime value)
        {
            return value.Kind switch
            {
                DateTimeKind.Utc => value,
                DateTimeKind.Local => value.ToUniversalTime(),
                _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
            };
        }
    }
}
