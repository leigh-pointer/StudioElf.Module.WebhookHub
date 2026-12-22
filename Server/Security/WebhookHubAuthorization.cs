using System.Security.Claims;
using Oqtane.Security;
using Oqtane.Shared;

namespace StudioElf.Module.WebhookHub.Security
{
    /// <summary>
    /// Maps Webhook Hub administrative capabilities to Oqtane module permissions.
    /// Existing Edit permission remains compatible with all management capabilities.
    /// </summary>
    public static class WebhookHubAuthorization
    {
        public static bool IsAuthorized(
            IUserPermissions userPermissions,
            ClaimsPrincipal user,
            int siteId,
            int moduleId,
            string capability)
        {
            var edit = userPermissions.IsAuthorized(
                user,
                siteId,
                EntityNames.Module,
                moduleId,
                PermissionNames.Edit);

            if (capability == PermissionNames.View)
            {
                return edit || userPermissions.IsAuthorized(
                    user,
                    siteId,
                    EntityNames.Module,
                    moduleId,
                    PermissionNames.View);
            }

            return edit || userPermissions.IsAuthorized(
                user,
                siteId,
                EntityNames.Module,
                moduleId,
                capability);
        }
    }
}
