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
using StudioElf.Module.WebhookHub.Delivery;
using StudioElf.Module.WebhookHub.Repository;
using StudioElf.Module.WebhookHub.Security;

namespace StudioElf.Module.WebhookHub.Services
{
    /// <summary>
    /// Site-scoped endpoint administration with Oqtane permission checks.
    /// </summary>
    public class WebhookEndpointService : IWebhookEndpointService
    {
        private const int _defaultTimeoutSeconds = 30;
        private const int _maxTimeoutSeconds = 600;

        private readonly IWebhookEndpointRepository _repository;
        private readonly IWebhookDestinationValidator _destinationValidator;
        private readonly IWebhookSecretProtector _secretProtector;
        private readonly IUserPermissions _userPermissions;
        private readonly ILogManager _logger;
        private readonly IHttpContextAccessor _accessor;
        private readonly Alias _alias;

        public WebhookEndpointService(
            IWebhookEndpointRepository repository,
            IWebhookDestinationValidator destinationValidator,
            IWebhookSecretProtector secretProtector,
            IUserPermissions userPermissions,
            ITenantManager tenantManager,
            ILogManager logger,
            IHttpContextAccessor accessor)
        {
            _repository = repository;
            _destinationValidator = destinationValidator;
            _secretProtector = secretProtector;
            _userPermissions = userPermissions;
            _logger = logger;
            _accessor = accessor;
            _alias = tenantManager.GetAlias();
        }

        public async Task<List<Models.WebhookEndpoint>> GetEndpointsAsync(
            int moduleId,
            CancellationToken cancellationToken = default)
        {
            if (!IsAuthorized(moduleId, PermissionNames.View))
            {
                _logger.Log(_alias.SiteId, LogLevel.Error, this, LogFunction.Security, "Unauthorized Webhook Endpoint Get Attempt {ModuleId}", moduleId);
                return new List<Models.WebhookEndpoint>();
            }

            return (await _repository.GetEndpointsAsync(_alias.SiteId, cancellationToken)).ToList();
        }

        public async Task<Models.WebhookEndpoint> GetEndpointAsync(
            int webhookEndpointId,
            int moduleId,
            CancellationToken cancellationToken = default)
        {
            if (!IsAuthorized(moduleId, PermissionNames.View))
            {
                _logger.Log(_alias.SiteId, LogLevel.Error, this, LogFunction.Security, "Unauthorized Webhook Endpoint Get Attempt {WebhookEndpointId} {ModuleId}", webhookEndpointId, moduleId);
                return null;
            }

            return await _repository.GetEndpointAsync(webhookEndpointId, _alias.SiteId, cancellationToken);
        }

        public async Task<Models.WebhookEndpoint> AddEndpointAsync(
            Models.WebhookEndpoint endpoint,
            int moduleId,
            CancellationToken cancellationToken = default)
        {
            if (!IsAuthorized(moduleId, WebhookHubPermissions.ManageEndpoints))
            {
                _logger.Log(_alias.SiteId, LogLevel.Error, this, LogFunction.Security, "Unauthorized Webhook Endpoint Add Attempt {ModuleId}", moduleId);
                return null;
            }

            if (!Validate(endpoint, out var reason))
            {
                _logger.Log(_alias.SiteId, LogLevel.Warning, this, LogFunction.Security, "Webhook Endpoint Security Validation Failed {Reason} {ModuleId}", reason, moduleId);
                return null;
            }

            endpoint.SiteId = _alias.SiteId;
            endpoint.ProtectedSecret = null;
            endpoint = await _repository.AddEndpointAsync(endpoint, cancellationToken);
            _logger.Log(_alias.SiteId, LogLevel.Information, this, LogFunction.Create, "Webhook Endpoint Created {WebhookEndpointId} {Enabled}", endpoint.WebhookEndpointId, endpoint.IsEnabled);
            return endpoint;
        }

        public async Task<Models.WebhookEndpoint> UpdateEndpointAsync(
            Models.WebhookEndpoint endpoint,
            int moduleId,
            CancellationToken cancellationToken = default)
        {
            if (!IsAuthorized(moduleId, WebhookHubPermissions.ManageEndpoints))
            {
                _logger.Log(_alias.SiteId, LogLevel.Error, this, LogFunction.Security, "Unauthorized Webhook Endpoint Update Attempt {ModuleId}", moduleId);
                return null;
            }

            if (!Validate(endpoint, out var reason))
            {
                _logger.Log(_alias.SiteId, LogLevel.Warning, this, LogFunction.Security, "Webhook Endpoint Security Validation Failed {Reason} {ModuleId}", reason, moduleId);
                return null;
            }

            var existing = await _repository.GetEndpointAsync(endpoint.WebhookEndpointId, _alias.SiteId, cancellationToken);
            if (existing == null)
            {
                _logger.Log(_alias.SiteId, LogLevel.Error, this, LogFunction.Security, "Webhook Endpoint Update Attempt For Unknown Endpoint {WebhookEndpointId} {ModuleId}", endpoint.WebhookEndpointId, moduleId);
                return null;
            }

            var wasEnabled = existing.IsEnabled;
            existing.Name = endpoint.Name;
            existing.Url = endpoint.Url;
            existing.IsEnabled = endpoint.IsEnabled;
            existing.TimeoutSeconds = endpoint.TimeoutSeconds;

            existing = await _repository.UpdateEndpointAsync(existing, cancellationToken);
            _logger.Log(_alias.SiteId, LogLevel.Information, this, LogFunction.Update, "Webhook Endpoint Updated {WebhookEndpointId} {Enabled}", existing.WebhookEndpointId, existing.IsEnabled);

            if (wasEnabled != existing.IsEnabled)
            {
                if (existing.IsEnabled)
                {
                    _logger.Log(_alias.SiteId, LogLevel.Information, this, LogFunction.Update, "Webhook Endpoint Enabled {WebhookEndpointId}", existing.WebhookEndpointId);
                }
                else
                {
                    _logger.Log(_alias.SiteId, LogLevel.Information, this, LogFunction.Update, "Webhook Endpoint Disabled {WebhookEndpointId}", existing.WebhookEndpointId);
                }
            }

            return existing;
        }

        public async Task DeleteEndpointAsync(
            int webhookEndpointId,
            int moduleId,
            CancellationToken cancellationToken = default)
        {
            if (!IsAuthorized(moduleId, WebhookHubPermissions.ManageEndpoints))
            {
                _logger.Log(_alias.SiteId, LogLevel.Error, this, LogFunction.Security, "Unauthorized Webhook Endpoint Delete Attempt {WebhookEndpointId} {ModuleId}", webhookEndpointId, moduleId);
                return;
            }

            await _repository.DeleteEndpointAsync(webhookEndpointId, _alias.SiteId, cancellationToken);
            _logger.Log(_alias.SiteId, LogLevel.Information, this, LogFunction.Delete, "Webhook Endpoint Deleted {WebhookEndpointId}", webhookEndpointId);
        }

        public async Task<Models.WebhookEndpointSecretResult> RotateSecretAsync(
            int webhookEndpointId,
            int moduleId,
            CancellationToken cancellationToken = default)
        {
            if (!IsAuthorized(moduleId, WebhookHubPermissions.ManageSecurity))
            {
                _logger.Log(_alias.SiteId, LogLevel.Error, this, LogFunction.Security, "Unauthorized Webhook Endpoint Secret Rotation Attempt {WebhookEndpointId} {ModuleId}", webhookEndpointId, moduleId);
                return null;
            }

            var endpoint = await _repository.GetEndpointAsync(webhookEndpointId, _alias.SiteId, cancellationToken);
            if (endpoint == null)
            {
                _logger.Log(_alias.SiteId, LogLevel.Error, this, LogFunction.Security, "Webhook Endpoint Secret Rotation Attempt For Unknown Endpoint {WebhookEndpointId} {ModuleId}", webhookEndpointId, moduleId);
                return null;
            }

            var hadSecret = !string.IsNullOrEmpty(endpoint.ProtectedSecret);
            var secret = WebhookSecretGenerator.Generate();
            endpoint.ProtectedSecret = _secretProtector.Protect(secret);
            await _repository.UpdateEndpointAsync(endpoint, cancellationToken);

            if (hadSecret)
            {
                _logger.Log(_alias.SiteId, LogLevel.Information, this, LogFunction.Security, "Webhook Endpoint Secret Rotated {WebhookEndpointId}", webhookEndpointId);
            }
            else
            {
                _logger.Log(_alias.SiteId, LogLevel.Information, this, LogFunction.Security, "Webhook Endpoint Secret Generated {WebhookEndpointId}", webhookEndpointId);
            }

            return new Models.WebhookEndpointSecretResult
            {
                WebhookEndpointId = webhookEndpointId,
                Secret = secret
            };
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

        private bool Validate(Models.WebhookEndpoint endpoint, out string reason)
        {
            reason = string.Empty;

            if (endpoint == null)
            {
                reason = "EndpointRequired";
                return false;
            }

            if (string.IsNullOrWhiteSpace(endpoint.Name) || endpoint.Name.Length > 200)
            {
                reason = "InvalidName";
                return false;
            }

            if (endpoint.TimeoutSeconds == 0)
            {
                endpoint.TimeoutSeconds = _defaultTimeoutSeconds;
            }

            if (endpoint.TimeoutSeconds < 1 || endpoint.TimeoutSeconds > _maxTimeoutSeconds)
            {
                reason = "InvalidTimeout";
                return false;
            }

            try
            {
                // Destination URLs may contain signed query parameters; never log the URL.
                _destinationValidator.ValidatePolicy(endpoint.Url);
            }
            catch (WebhookDestinationException)
            {
                reason = "DestinationPolicy";
                return false;
            }

            return true;
        }
    }
}
