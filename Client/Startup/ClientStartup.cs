using Microsoft.Extensions.DependencyInjection;
using System.Linq;
using Oqtane.Services;
using StudioElf.Module.WebhookHub.Services;

namespace StudioElf.Module.WebhookHub.Startup
{
    public class ClientStartup : IClientStartup
    {
        public void ConfigureServices(IServiceCollection services)
        {
            if (!services.Any(s => s.ServiceType == typeof(IWebhookHubService)))
            {
                services.AddScoped<IWebhookHubService, ClientWebhookHubService>();
            }
        }
    }
}
