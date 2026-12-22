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
using StudioElf.Module.WebhookHub.Repository;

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
        private readonly IUserPermissions _userPermissions;
        private readonly ILogManager _logger;
        private readonly IHttpContextAccessor _accessor;
        private readonly Alias _alias;

        public WebhookEndpointService(
            IWebhookEndpointRepository repository,
            IUserPermissions userPermissions,
            ITenantManager tenantManager,
            ILogManager logger,
            IHttpContextAccessor accessor)
        {
            _repository = repository;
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
                _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized Webhook Endpoint Get Attempt {ModuleId}", moduleId);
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
                _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized Webhook Endpoint Get Attempt {WebhookEndpointId} {ModuleId}", webhookEndpointId, moduleId);
                return null;
            }

            return await _repository.GetEndpointAsync(webhookEndpointId, _alias.SiteId, cancellationToken);
        }

        public async Task<Models.WebhookEndpoint> AddEndpointAsync(
            Models.WebhookEndpoint endpoint,
            int moduleId,
            CancellationToken cancellationToken = default)
        {
            if (!IsAuthorized(moduleId, PermissionNames.Edit))
            {
                _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized Webhook Endpoint Add Attempt {ModuleId}", moduleId);
                return null;
            }

            if (!Validate(endpoint))
            {
                return null;
            }

            endpoint.SiteId = _alias.SiteId;
            endpoint = await _repository.AddEndpointAsync(endpoint, cancellationToken);
            _logger.Log(LogLevel.Information, this, LogFunction.Create, "Webhook Endpoint Added {WebhookEndpointId} {SiteId}", endpoint.WebhookEndpointId, endpoint.SiteId);
            return endpoint;
        }

        public async Task<Models.WebhookEndpoint> UpdateEndpointAsync(
            Models.WebhookEndpoint endpoint,
            int moduleId,
            CancellationToken cancellationToken = default)
        {
            if (!IsAuthorized(moduleId, PermissionNames.Edit))
            {
                _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized Webhook Endpoint Update Attempt {ModuleId}", moduleId);
                return null;
            }

            if (!Validate(endpoint))
            {
                return null;
            }

            var existing = await _repository.GetEndpointAsync(endpoint.WebhookEndpointId, _alias.SiteId, cancellationToken);
            if (existing == null)
            {
                _logger.Log(LogLevel.Error, this, LogFunction.Security, "Webhook Endpoint Update Attempt For Unknown Endpoint {WebhookEndpointId} {ModuleId}", endpoint.WebhookEndpointId, moduleId);
                return null;
            }

            existing.Name = endpoint.Name;
            existing.Url = endpoint.Url;
            existing.IsEnabled = endpoint.IsEnabled;
            existing.TimeoutSeconds = endpoint.TimeoutSeconds;

            existing = await _repository.UpdateEndpointAsync(existing, cancellationToken);
            _logger.Log(LogLevel.Information, this, LogFunction.Update, "Webhook Endpoint Updated {WebhookEndpointId} {SiteId}", existing.WebhookEndpointId, existing.SiteId);
            return existing;
        }

        public async Task DeleteEndpointAsync(
            int webhookEndpointId,
            int moduleId,
            CancellationToken cancellationToken = default)
        {
            if (!IsAuthorized(moduleId, PermissionNames.Edit))
            {
                _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized Webhook Endpoint Delete Attempt {WebhookEndpointId} {ModuleId}", webhookEndpointId, moduleId);
                return;
            }

            await _repository.DeleteEndpointAsync(webhookEndpointId, _alias.SiteId, cancellationToken);
            _logger.Log(LogLevel.Information, this, LogFunction.Delete, "Webhook Endpoint Deleted {WebhookEndpointId} {SiteId}", webhookEndpointId, _alias.SiteId);
        }

        private bool IsAuthorized(int moduleId, string permissionName)
        {
            return _userPermissions.IsAuthorized(
                _accessor.HttpContext.User,
                _alias.SiteId,
                EntityNames.Module,
                moduleId,
                permissionName);
        }

        private bool Validate(Models.WebhookEndpoint endpoint)
        {
            if (endpoint == null)
            {
                _logger.Log(LogLevel.Error, this, LogFunction.Create, "Webhook Endpoint Validation Failed: Endpoint Is Required");
                return false;
            }

            if (string.IsNullOrWhiteSpace(endpoint.Name) || endpoint.Name.Length > 200)
            {
                _logger.Log(LogLevel.Error, this, LogFunction.Create, "Webhook Endpoint Validation Failed: Invalid Name");
                return false;
            }

            if (string.IsNullOrWhiteSpace(endpoint.Url)
                || endpoint.Url.Length > 2000
                || !Uri.TryCreate(endpoint.Url, UriKind.Absolute, out var uri)
                || uri.Scheme != Uri.UriSchemeHttps
                || !string.IsNullOrEmpty(uri.UserInfo))
            {
                // Destination URLs may contain signed query parameters; never log the URL.
                _logger.Log(LogLevel.Error, this, LogFunction.Security, "Webhook Endpoint Validation Failed: Invalid Or Non-HTTPS Url");
                return false;
            }

            if (endpoint.TimeoutSeconds == 0)
            {
                endpoint.TimeoutSeconds = _defaultTimeoutSeconds;
            }

            if (endpoint.TimeoutSeconds < 1 || endpoint.TimeoutSeconds > _maxTimeoutSeconds)
            {
                _logger.Log(LogLevel.Error, this, LogFunction.Create, "Webhook Endpoint Validation Failed: Invalid Timeout {TimeoutSeconds}", endpoint.TimeoutSeconds);
                return false;
            }

            return true;
        }
    }
}
