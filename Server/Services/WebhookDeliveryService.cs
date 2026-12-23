using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Oqtane.Enums;
using Oqtane.Infrastructure;
using Oqtane.Models;
using Oqtane.Security;
using Oqtane.Shared;
using StudioElf.Module.WebhookHub.Administration;
using StudioElf.Module.WebhookHub.Delivery;
using StudioElf.Module.WebhookHub.Events;
using StudioElf.Module.WebhookHub.Enums;
using StudioElf.Module.WebhookHub.Repository;
using StudioElf.Module.WebhookHub.Security;

namespace StudioElf.Module.WebhookHub.Services
{
    /// <summary>
    /// Site-scoped delivery and attempt status, manual retry and delivery history clearing.
    /// </summary>
    public class WebhookDeliveryService : IWebhookDeliveryService
    {
        private const string _oqtaneFrameworkEventType = "oqtane.framework.event";

        private readonly IWebhookDeliveryRepository _deliveries;
        private readonly IWebhookDeliveryAttemptRepository _attempts;
        private readonly IWebhookEventRepository _events;
        private readonly IWebhookSubscriptionRepository _subscriptions;
        private readonly IWebhookEndpointRepository _endpoints;
        private readonly IWebhookDestinationValidator _destinationValidator;
        private readonly IUserPermissions _userPermissions;
        private readonly IWebhookEventRegistry _registry;
        private readonly WebhookAdministrationOptions _administrationOptions;
        private readonly ILogManager _logger;
        private readonly IHttpContextAccessor _accessor;
        private readonly TimeProvider _timeProvider;
        private readonly Alias _alias;

        public WebhookDeliveryService(
            IWebhookDeliveryRepository deliveries,
            IWebhookDeliveryAttemptRepository attempts,
            IWebhookEventRepository events,
            IWebhookSubscriptionRepository subscriptions,
            IWebhookEndpointRepository endpoints,
            IWebhookDestinationValidator destinationValidator,
            IUserPermissions userPermissions,
            ITenantManager tenantManager,
            ILogManager logger,
            IHttpContextAccessor accessor,
            TimeProvider timeProvider,
            IWebhookEventRegistry registry,
            WebhookAdministrationOptions administrationOptions)
        {
            _deliveries = deliveries;
            _attempts = attempts;
            _events = events;
            _subscriptions = subscriptions;
            _endpoints = endpoints;
            _destinationValidator = destinationValidator;
            _userPermissions = userPermissions;
            _registry = registry;
            _administrationOptions = administrationOptions;
            _logger = logger;
            _accessor = accessor;
            _timeProvider = timeProvider;
            _alias = tenantManager.GetAlias();
        }

        public async Task<List<Models.WebhookDelivery>> GetDeliveriesAsync(
            int moduleId,
            CancellationToken cancellationToken = default)
        {
            if (!IsAuthorized(moduleId, PermissionNames.View))
            {
                _logger.Log(_alias.SiteId, LogLevel.Error, this, LogFunction.Security, "Unauthorized Webhook Delivery Get Attempt {ModuleId}", moduleId);
                return new List<Models.WebhookDelivery>();
            }

            var canViewDiagnostics = IsAuthorized(moduleId, WebhookHubPermissions.ViewDiagnostics);
            var canViewPayloads = canViewDiagnostics && _administrationOptions.ShowEventPayloads;
            var deliveries = (await _deliveries.GetDeliveriesAsync(_alias.SiteId, cancellationToken)).ToList();
            var subscriptions = (await _subscriptions.GetSubscriptionsAsync(_alias.SiteId, cancellationToken))
                .ToDictionary(item => item.WebhookSubscriptionId);
            var endpoints = (await _endpoints.GetEndpointsAsync(_alias.SiteId, cancellationToken))
                .ToDictionary(item => item.WebhookEndpointId);

            foreach (var delivery in deliveries)
            {
                if (subscriptions.TryGetValue(delivery.WebhookSubscriptionId, out var subscription)
                    && endpoints.TryGetValue(subscription.WebhookEndpointId, out var endpoint))
                {
                    delivery.EndpointName = endpoint.Name;
                }

                var webhookEvent = await _events.GetEventAsync(delivery.EventId, _alias.SiteId, cancellationToken);
                delivery.EventType = webhookEvent?.EventType;

                if (webhookEvent != null)
                {
                    delivery.ModuleId = webhookEvent.ModuleId;
                    delivery.OccurredUtc = webhookEvent.OccurredUtc;
                    delivery.SchemaVersion = webhookEvent.SchemaVersion;

                    if (_registry.TryGetRegistration(webhookEvent.EventType, out var registration))
                    {
                        delivery.Publisher = registration.Publisher;
                    }

                    PopulateReferenceSummary(delivery, webhookEvent);

                    if (canViewPayloads)
                    {
                        delivery.Payload = webhookEvent.Payload;
                    }
                }

                if (!canViewDiagnostics)
                {
                    delivery.LastError = null;
                    delivery.LastFailureCategory = null;
                }
            }

            return deliveries;
        }

        private static void PopulateReferenceSummary(Models.WebhookDelivery delivery, Models.WebhookEvent webhookEvent)
        {
            if (!string.Equals(webhookEvent.EventType, _oqtaneFrameworkEventType, StringComparison.OrdinalIgnoreCase)
                || string.IsNullOrWhiteSpace(webhookEvent.Payload))
            {
                return;
            }

            try
            {
                using var document = JsonDocument.Parse(webhookEvent.Payload);
                var root = document.RootElement;
                if (root.ValueKind != JsonValueKind.Object)
                {
                    return;
                }

                if (root.TryGetProperty("entityName", out var entityName)
                    && entityName.ValueKind == JsonValueKind.String)
                {
                    delivery.EntityName = entityName.GetString();
                }

                if (root.TryGetProperty("entityId", out var entityId)
                    && entityId.TryGetInt32(out var parsedEntityId))
                {
                    delivery.EntityId = parsedEntityId;
                }

                if (root.TryGetProperty("action", out var action)
                    && action.ValueKind == JsonValueKind.String)
                {
                    delivery.Action = action.GetString();
                }
            }
            catch (JsonException)
            {
                // Malformed payloads do not prevent delivery administration from loading.
            }
        }

        public async Task<List<Models.WebhookDeliveryAttempt>> GetAttemptsAsync(
            int webhookDeliveryId,
            int moduleId,
            CancellationToken cancellationToken = default)
        {
            if (!IsAuthorized(moduleId, WebhookHubPermissions.ViewDiagnostics))
            {
                _logger.Log(_alias.SiteId, LogLevel.Error, this, LogFunction.Security, "Unauthorized Webhook Delivery Attempt Get Attempt {WebhookDeliveryId} {ModuleId}", webhookDeliveryId, moduleId);
                return new List<Models.WebhookDeliveryAttempt>();
            }

            return (await _attempts.GetAttemptsAsync(webhookDeliveryId, _alias.SiteId, cancellationToken)).ToList();
        }

        public async Task<Models.WebhookDelivery> RetryDeliveryAsync(
            int webhookDeliveryId,
            int moduleId,
            CancellationToken cancellationToken = default)
        {
            if (!IsAuthorized(moduleId, WebhookHubPermissions.RetryDeliveries))
            {
                _logger.Log(_alias.SiteId, LogLevel.Error, this, LogFunction.Security, "Unauthorized Webhook Delivery Retry Attempt {WebhookDeliveryId} {ModuleId}", webhookDeliveryId, moduleId);
                return null;
            }

            var delivery = await _deliveries.GetDeliveryAsync(webhookDeliveryId, _alias.SiteId, cancellationToken);
            if (delivery == null)
            {
                _logger.Log(_alias.SiteId, LogLevel.Warning, this, LogFunction.Security, "Webhook Delivery Retry Attempt For Unknown Delivery {WebhookDeliveryId} {ModuleId}", webhookDeliveryId, moduleId);
                return null;
            }

            if (delivery.Status != WebhookDeliveryStatus.Failed)
            {
                _logger.Log(_alias.SiteId, LogLevel.Warning, this, LogFunction.Security, "Webhook Delivery Retry Attempt For Ineligible Delivery {WebhookDeliveryId} {Status}", webhookDeliveryId, delivery.Status);
                return null;
            }

            var subscription = await _subscriptions.GetSubscriptionAsync(delivery.WebhookSubscriptionId, _alias.SiteId, cancellationToken);
            if (subscription == null)
            {
                _logger.Log(_alias.SiteId, LogLevel.Warning, this, LogFunction.Security, "Webhook Delivery Retry Rejected: Subscription Not Found {WebhookDeliveryId}", webhookDeliveryId);
                return null;
            }

            var endpoint = await _endpoints.GetEndpointAsync(subscription.WebhookEndpointId, _alias.SiteId, cancellationToken);
            if (endpoint == null || !endpoint.IsEnabled || string.IsNullOrEmpty(endpoint.ProtectedSecret))
            {
                _logger.Log(_alias.SiteId, LogLevel.Warning, this, LogFunction.Security, "Webhook Delivery Retry Rejected: Endpoint Not Eligible {WebhookDeliveryId}", webhookDeliveryId);
                return null;
            }

            try
            {
                _destinationValidator.ValidatePolicy(endpoint.Url);
                _destinationValidator.ValidatePolicy(delivery.DestinationUrl);
            }
            catch (WebhookDestinationException)
            {
                _logger.Log(_alias.SiteId, LogLevel.Warning, this, LogFunction.Security, "Webhook Delivery Retry Rejected: Destination Policy {WebhookDeliveryId}", webhookDeliveryId);
                return null;
            }

            var now = _timeProvider.GetUtcNow().UtcDateTime;
            var requeued = await _deliveries.RequeueFailedDeliveryAsync(webhookDeliveryId, _alias.SiteId, now, cancellationToken);
            if (!requeued)
            {
                _logger.Log(_alias.SiteId, LogLevel.Warning, this, LogFunction.Security, "Webhook Delivery Retry Rejected: Delivery State Changed {WebhookDeliveryId}", webhookDeliveryId);
                return null;
            }

            _logger.Log(
                _alias.SiteId,
                LogLevel.Information,
                this,
                LogFunction.Security,
                "Manual retry requested {WebhookDeliveryId} {EventId}",
                webhookDeliveryId,
                delivery.EventId);

            return await _deliveries.GetDeliveryAsync(webhookDeliveryId, _alias.SiteId, cancellationToken);
        }

        public async Task<int> ClearDeliveriesAsync(
            int moduleId,
            CancellationToken cancellationToken = default)
        {
            if (!IsAuthorized(moduleId, WebhookHubPermissions.RetryDeliveries))
            {
                _logger.Log(_alias.SiteId, LogLevel.Error, this, LogFunction.Security, "Unauthorized Webhook Delivery Clear Attempt {ModuleId}", moduleId);
                return 0;
            }

            var deletedDeliveries = await _deliveries.ClearDeliveriesAsync(_alias.SiteId, cancellationToken);

            _logger.Log(
                _alias.SiteId,
                LogLevel.Information,
                this,
                LogFunction.Delete,
                "Webhook delivery history cleared {DeletedCount} {SiteId}",
                deletedDeliveries,
                _alias.SiteId);

            return deletedDeliveries;
        }

        private bool IsAuthorized(int moduleId, string capability)
        {
            return WebhookHubAuthorization.IsAuthorized(
                _userPermissions,
                _accessor.HttpContext.User,
                _alias.SiteId,
                moduleId,
                capability);
        }
    }
}
