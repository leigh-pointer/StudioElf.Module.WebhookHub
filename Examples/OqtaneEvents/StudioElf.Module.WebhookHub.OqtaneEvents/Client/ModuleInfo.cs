using Oqtane.Models;
using Oqtane.Modules;

namespace StudioElf.Module.WebhookHub.OqtaneEvents
{
    public class ModuleInfo : IModule
    {
        public ModuleDefinition ModuleDefinition => new ModuleDefinition
        {
            Name = "OqtaneEvents",
            Description = "Example module that publishes native Oqtane framework events through StudioElf Webhook Hub.",
            Version = "1.0.0",
            ServerManagerType = "StudioElf.Module.WebhookHub.OqtaneEvents.Manager.OqtaneEventsManager, StudioElf.Module.WebhookHub.OqtaneEvents.Server.Oqtane",
            ReleaseVersions = "1.0.0",
            Dependencies = "StudioElf.Module.WebhookHub.OqtaneEvents.Shared.Oqtane,StudioElf.WebhookHub.Abstractions",
            PackageName = "StudioElf.Module.WebhookHub.OqtaneEvents"
        };
    }
}
