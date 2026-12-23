using Oqtane.Infrastructure;
using Oqtane.Models;

namespace StudioElf.Module.WebhookHub.OqtaneEvents.Manager
{
    /// <summary>
    /// Installer for the example module. The module has no database tables or migrations.
    /// </summary>
    public class OqtaneEventsManager : IInstallable
    {
        public bool Install(Tenant tenant, string version)
        {
            return true;
        }

        public bool Uninstall(Tenant tenant)
        {
            return true;
        }
    }
}
