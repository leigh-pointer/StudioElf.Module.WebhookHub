using Oqtane.Models;
using Oqtane.Modules;

namespace StudioElf.Module.WebhookHub
{
    public class ModuleInfo : IModule
    {
        public ModuleDefinition ModuleDefinition => new ModuleDefinition
        {
            Name = "WebhookHub",
            Description = "Reliable event delivery for Oqtane. A reusable integration foundation connecting Oqtane modules business events and external systems",
            Version = "1.0.0",
            ServerManagerType = "StudioElf.Module.WebhookHub.Manager.WebhookHubManager, StudioElf.Module.WebhookHub.Server.Oqtane",
            ReleaseVersions = "1.0.0,1.0.0.1,1.0.0.2,1.0.0.3",
            Dependencies = "StudioElf.Module.WebhookHub.Shared.Oqtane,StudioElf.WebhookHub.Abstractions",
            PermissionNames = WebhookHubPermissions.PermissionNamesList,
            PackageName = "StudioElf.Module.WebhookHub"
        };
    }
}
