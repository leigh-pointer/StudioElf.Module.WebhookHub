using Microsoft.AspNetCore.Builder; 
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Oqtane.Infrastructure;
using StudioElf.Module.WebhookHub.Repository;
using StudioElf.Module.WebhookHub.Services;

namespace StudioElf.Module.WebhookHub.Startup
{
    public class ServerStartup : IServerStartup
    {
        public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {
            // not implemented
        }

        public void ConfigureMvc(IMvcBuilder mvcBuilder)
        {
            // not implemented
        }

        public void ConfigureServices(IServiceCollection services)
        {
            services.AddTransient<IWebhookHubService, ServerWebhookHubService>();
            services.AddDbContextFactory<WebhookHubContext>(opt => { }, ServiceLifetime.Transient);
        }
    }
}
