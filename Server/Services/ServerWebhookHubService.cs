using System.Collections.Generic;
using System.Linq;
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
    public class ServerWebhookHubService : IWebhookHubService
    {
        private readonly IWebhookHubRepository _WebhookHubRepository;
        private readonly IUserPermissions _userPermissions;
        private readonly ILogManager _logger;
        private readonly IHttpContextAccessor _accessor;
        private readonly Alias _alias;

        public ServerWebhookHubService(IWebhookHubRepository WebhookHubRepository, IUserPermissions userPermissions, ITenantManager tenantManager, ILogManager logger, IHttpContextAccessor accessor)
        {
            _WebhookHubRepository = WebhookHubRepository;
            _userPermissions = userPermissions;
            _logger = logger;
            _accessor = accessor;
            _alias = tenantManager.GetAlias();
        }

        public Task<List<Models.WebhookHub>> GetWebhookHubsAsync(int ModuleId)
        {
            if (_userPermissions.IsAuthorized(_accessor.HttpContext.User, _alias.SiteId, EntityNames.Module, ModuleId, PermissionNames.View))
            {
                return Task.FromResult(_WebhookHubRepository.GetWebhookHubs(ModuleId).ToList());
            }
            else
            {
                _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized WebhookHub Get Attempt {ModuleId}", ModuleId);
                return null;
            }
        }

        public Task<Models.WebhookHub> GetWebhookHubAsync(int WebhookHubId, int ModuleId)
        {
            if (_userPermissions.IsAuthorized(_accessor.HttpContext.User, _alias.SiteId, EntityNames.Module, ModuleId, PermissionNames.View))
            {
                return Task.FromResult(_WebhookHubRepository.GetWebhookHub(WebhookHubId));
            }
            else
            {
                _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized WebhookHub Get Attempt {WebhookHubId} {ModuleId}", WebhookHubId, ModuleId);
                return null;
            }
        }

        public Task<Models.WebhookHub> AddWebhookHubAsync(Models.WebhookHub WebhookHub)
        {
            if (_userPermissions.IsAuthorized(_accessor.HttpContext.User, _alias.SiteId, EntityNames.Module, WebhookHub.ModuleId, PermissionNames.Edit))
            {
                WebhookHub = _WebhookHubRepository.AddWebhookHub(WebhookHub);
                _logger.Log(LogLevel.Information, this, LogFunction.Create, "WebhookHub Added {WebhookHub}", WebhookHub);
            }
            else
            {
                _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized WebhookHub Add Attempt {WebhookHub}", WebhookHub);
                WebhookHub = null;
            }
            return Task.FromResult(WebhookHub);
        }

        public Task<Models.WebhookHub> UpdateWebhookHubAsync(Models.WebhookHub WebhookHub)
        {
            if (_userPermissions.IsAuthorized(_accessor.HttpContext.User, _alias.SiteId, EntityNames.Module, WebhookHub.ModuleId, PermissionNames.Edit))
            {
                WebhookHub = _WebhookHubRepository.UpdateWebhookHub(WebhookHub);
                _logger.Log(LogLevel.Information, this, LogFunction.Update, "WebhookHub Updated {WebhookHub}", WebhookHub);
            }
            else
            {
                _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized WebhookHub Update Attempt {WebhookHub}", WebhookHub);
                WebhookHub = null;
            }
            return Task.FromResult(WebhookHub);
        }

        public Task DeleteWebhookHubAsync(int WebhookHubId, int ModuleId)
        {
            if (_userPermissions.IsAuthorized(_accessor.HttpContext.User, _alias.SiteId, EntityNames.Module, ModuleId, PermissionNames.Edit))
            {
                _WebhookHubRepository.DeleteWebhookHub(WebhookHubId);
                _logger.Log(LogLevel.Information, this, LogFunction.Delete, "WebhookHub Deleted {WebhookHubId}", WebhookHubId);
            }
            else
            {
                _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized WebhookHub Delete Attempt {WebhookHubId} {ModuleId}", WebhookHubId, ModuleId);
            }
            return Task.CompletedTask;
        }
    }
}
