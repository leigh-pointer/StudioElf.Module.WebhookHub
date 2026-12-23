using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Oqtane.Infrastructure;
using StudioElf.Module.WebhookHub.OqtaneEvents.Configuration;
using StudioElf.Module.WebhookHub.OqtaneEvents.Events;

namespace StudioElf.Module.WebhookHub.OqtaneEvents.Startup
{
    /// <summary>
    /// Registers the native Oqtane framework event type and capture filter with Webhook Hub.
    /// The subscriber itself is discovered automatically by Oqtane through IEventSubscriber.
    /// </summary>
    public class ServerStartup : IServerStartup
    {
        public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {
            // not required
        }

        public void ConfigureMvc(IMvcBuilder mvcBuilder)
        {
            // not required
        }

        public void ConfigureServices(IServiceCollection services)
        {
            services.AddSingleton(sp => OqtaneEventsOptions.FromConfiguration(sp.GetService<IConfigurationRoot>()));
            services.AddSingleton(OqtaneFrameworkEventRegistration.Create());
        }
    }
}
