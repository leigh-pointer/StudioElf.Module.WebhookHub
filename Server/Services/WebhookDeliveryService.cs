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
    /// Read-only, site-scoped delivery and attempt status for administration.
    /// </summary>
    public class WebhookDeliveryService : IWebhookDeliveryService
    {
        private readonly IWebhookDeliveryRepository _deliveries;
        private readonly IWebhookDeliveryAttemptRepository _attempts;
        private readonly IUserPermissions _userPermissions;
        private readonly ILogManager _logger;
        private readonly IHttpContextAccessor _accessor;
        private readonly Alias _alias;

        public WebhookDeliveryService(
            IWebhookDeliveryRepository deliveries,
            IWebhookDeliveryAttemptRepository attempts,
            IUserPermissions userPermissions,
            ITenantManager tenantManager,
            ILogManager logger,
            IHttpContextAccessor accessor)
        {
            _deliveries = deliveries;
            _attempts = attempts;
            _userPermissions = userPermissions;
            _logger = logger;
            _accessor = accessor;
            _alias = tenantManager.GetAlias();
        }

        public async Task<List<Models.WebhookDelivery>> GetDeliveriesAsync(
            int moduleId,
            CancellationToken cancellationToken = default)
        {
            if (!IsAuthorized(moduleId, PermissionNames.View))
            {
                _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized Webhook Delivery Get Attempt {ModuleId}", moduleId);
                return new List<Models.WebhookDelivery>();
            }

            return (await _deliveries.GetDeliveriesAsync(_alias.SiteId, cancellationToken)).ToList();
        }

        public async Task<List<Models.WebhookDeliveryAttempt>> GetAttemptsAsync(
            int webhookDeliveryId,
            int moduleId,
            CancellationToken cancellationToken = default)
        {
            if (!IsAuthorized(moduleId, PermissionNames.View))
            {
                _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized Webhook Delivery Attempt Get Attempt {WebhookDeliveryId} {ModuleId}", webhookDeliveryId, moduleId);
                return new List<Models.WebhookDeliveryAttempt>();
            }

            return (await _attempts.GetAttemptsAsync(webhookDeliveryId, _alias.SiteId, cancellationToken)).ToList();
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
    }
}
