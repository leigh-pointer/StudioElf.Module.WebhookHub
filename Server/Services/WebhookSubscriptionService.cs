using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Oqtane.Enums;
using Oqtane.Infrastructure;
using Oqtane.Models;
using Oqtane.Security;
using Oqtane.Shared;
using StudioElf.Module.WebhookHub.Events;
using StudioElf.Module.WebhookHub.Repository;
using StudioElf.Module.WebhookHub.Security;

namespace StudioElf.Module.WebhookHub.Services
{
    /// <summary>
    /// Site-scoped subscription administration with Oqtane permission checks and
    /// registered event type validation.
    /// </summary>
    public class WebhookSubscriptionService : IWebhookSubscriptionService
    {
        private readonly IWebhookSubscriptionRepository _repository;
        private readonly IWebhookEndpointRepository _endpoints;
        private readonly IWebhookEventRegistry _registry;
        private readonly IUserPermissions _userPermissions;
        private readonly ILogManager _logger;
        private readonly IHttpContextAccessor _accessor;
        private readonly Alias _alias;

        public WebhookSubscriptionService(
            IWebhookSubscriptionRepository repository,
            IWebhookEndpointRepository endpoints,
            IWebhookEventRegistry registry,
            IUserPermissions userPermissions,
            ITenantManager tenantManager,
            ILogManager logger,
            IHttpContextAccessor accessor)
        {
            _repository = repository;
            _endpoints = endpoints;
            _registry = registry;
            _userPermissions = userPermissions;
            _logger = logger;
            _accessor = accessor;
            _alias = tenantManager.GetAlias();
        }

        public async Task<List<Models.WebhookSubscription>> GetSubscriptionsAsync(
            int moduleId,
            CancellationToken cancellationToken = default)
        {
            if (!IsAuthorized(moduleId, PermissionNames.View))
            {
                _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized Webhook Subscription Get Attempt {ModuleId}", moduleId);
                return new List<Models.WebhookSubscription>();
            }

            return (await _repository.GetSubscriptionsAsync(_alias.SiteId, cancellationToken)).ToList();
        }

        public async Task<Models.WebhookSubscription> GetSubscriptionAsync(
            int webhookSubscriptionId,
            int moduleId,
            CancellationToken cancellationToken = default)
        {
            if (!IsAuthorized(moduleId, PermissionNames.View))
            {
                _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized Webhook Subscription Get Attempt {WebhookSubscriptionId} {ModuleId}", webhookSubscriptionId, moduleId);
                return null;
            }

            return await _repository.GetSubscriptionAsync(webhookSubscriptionId, _alias.SiteId, cancellationToken);
        }

        public Task<List<string>> GetRegisteredEventTypesAsync(
            int moduleId,
            CancellationToken cancellationToken = default)
        {
            if (!IsAuthorized(moduleId, PermissionNames.View))
            {
                _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized Webhook Event Types Get Attempt {ModuleId}", moduleId);
                return Task.FromResult(new List<string>());
            }

            var eventTypes = _registry.GetRegisteredEvents()
                .OrderBy(item => item, StringComparer.OrdinalIgnoreCase)
                .ToList();

            return Task.FromResult(eventTypes);
        }

        public Task<List<Models.WebhookEventTypeInfo>> GetEventTypesAsync(
            int moduleId,
            CancellationToken cancellationToken = default)
        {
            if (!IsAuthorized(moduleId, PermissionNames.View))
            {
                _logger.Log(_alias.SiteId, LogLevel.Error, this, LogFunction.Security, "Unauthorized Webhook Event Types Get Attempt {ModuleId}", moduleId);
                return Task.FromResult(new List<Models.WebhookEventTypeInfo>());
            }

            var eventTypes = _registry.GetRegistrations()
                .OrderBy(item => item.EventType, StringComparer.OrdinalIgnoreCase)
                .Select(item => new Models.WebhookEventTypeInfo
                {
                    EventType = item.EventType,
                    SchemaVersion = item.SchemaVersion,
                    DisplayName = item.DisplayName,
                    Description = item.Description,
                    Publisher = item.Publisher
                })
                .ToList();

            return Task.FromResult(eventTypes);
        }

        public async Task<Models.WebhookSubscription> AddSubscriptionAsync(
            Models.WebhookSubscription subscription,
            int moduleId,
            CancellationToken cancellationToken = default)
        {
            if (!IsAuthorized(moduleId, WebhookHubPermissions.ManageSubscriptions))
            {
                _logger.Log(_alias.SiteId, LogLevel.Error, this, LogFunction.Security, "Unauthorized Webhook Subscription Add Attempt {ModuleId}", moduleId);
                return null;
            }

            if (!await ValidateAsync(subscription, cancellationToken))
            {
                return null;
            }

            subscription.SiteId = _alias.SiteId;
            subscription = await _repository.AddSubscriptionAsync(subscription, cancellationToken);
            _logger.Log(LogLevel.Information, this, LogFunction.Create, "Webhook Subscription Added {WebhookSubscriptionId} {SiteId} {EventType}", subscription.WebhookSubscriptionId, subscription.SiteId, subscription.EventType);
            return subscription;
        }

        public async Task<Models.WebhookSubscription> UpdateSubscriptionAsync(
            Models.WebhookSubscription subscription,
            int moduleId,
            CancellationToken cancellationToken = default)
        {
            if (!IsAuthorized(moduleId, WebhookHubPermissions.ManageSubscriptions))
            {
                _logger.Log(_alias.SiteId, LogLevel.Error, this, LogFunction.Security, "Unauthorized Webhook Subscription Update Attempt {ModuleId}", moduleId);
                return null;
            }

            if (!await ValidateAsync(subscription, cancellationToken))
            {
                return null;
            }

            var existing = await _repository.GetSubscriptionAsync(subscription.WebhookSubscriptionId, _alias.SiteId, cancellationToken);
            if (existing == null)
            {
                _logger.Log(LogLevel.Error, this, LogFunction.Security, "Webhook Subscription Update Attempt For Unknown Subscription {WebhookSubscriptionId} {ModuleId}", subscription.WebhookSubscriptionId, moduleId);
                return null;
            }

            existing.WebhookEndpointId = subscription.WebhookEndpointId;
            existing.EventType = subscription.EventType;
            existing.IsEnabled = subscription.IsEnabled;

            existing = await _repository.UpdateSubscriptionAsync(existing, cancellationToken);
            _logger.Log(LogLevel.Information, this, LogFunction.Update, "Webhook Subscription Updated {WebhookSubscriptionId} {SiteId} {EventType}", existing.WebhookSubscriptionId, existing.SiteId, existing.EventType);
            return existing;
        }

        public async Task DeleteSubscriptionAsync(
            int webhookSubscriptionId,
            int moduleId,
            CancellationToken cancellationToken = default)
        {
            if (!IsAuthorized(moduleId, WebhookHubPermissions.ManageSubscriptions))
            {
                _logger.Log(_alias.SiteId, LogLevel.Error, this, LogFunction.Security, "Unauthorized Webhook Subscription Delete Attempt {WebhookSubscriptionId} {ModuleId}", webhookSubscriptionId, moduleId);
                return;
            }

            await _repository.DeleteSubscriptionAsync(webhookSubscriptionId, _alias.SiteId, cancellationToken);
            _logger.Log(LogLevel.Information, this, LogFunction.Delete, "Webhook Subscription Deleted {WebhookSubscriptionId} {SiteId}", webhookSubscriptionId, _alias.SiteId);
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

        private async Task<bool> ValidateAsync(
            Models.WebhookSubscription subscription,
            CancellationToken cancellationToken)
        {
            if (subscription == null)
            {
                _logger.Log(LogLevel.Error, this, LogFunction.Create, "Webhook Subscription Validation Failed: Subscription Is Required");
                return false;
            }

            if (!_registry.TryGetRegistration(subscription.EventType, out var registration))
            {
                _logger.Log(LogLevel.Error, this, LogFunction.Create, "Webhook Subscription Validation Failed: Unregistered Event Type {EventType}", subscription.EventType);
                return false;
            }

            subscription.EventType = registration.EventType;

            var endpoint = await _endpoints.GetEndpointAsync(subscription.WebhookEndpointId, _alias.SiteId, cancellationToken);
            if (endpoint == null)
            {
                _logger.Log(LogLevel.Error, this, LogFunction.Security, "Webhook Subscription Validation Failed: Unknown Endpoint {WebhookEndpointId} {SiteId}", subscription.WebhookEndpointId, _alias.SiteId);
                return false;
            }

            return true;
        }
    }
}
