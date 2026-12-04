using System;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Oqtane.Infrastructure;
using StudioElf.Module.WebhookHub.Events;
using StudioElf.Module.WebhookHub.Repository;
using StudioElf.Module.WebhookHub.Services;
using StudioElf.WebhookHub.Abstractions;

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

            // Phase 1 event publishing and capture
            services.TryAddSingleton(TimeProvider.System);
            services.AddSingleton<IWebhookEventRegistry>(sp => new WebhookEventRegistry(sp.GetServices<WebhookEventRegistration>()));
            services.AddTransient<WebhookEventEnvelopeFactory>();
            services.AddTransient<IWebhookEventRepository, WebhookEventRepository>();
            services.AddTransient<IWebhookSubscriptionMatcher, WebhookSubscriptionMatcher>();
            services.AddTransient<IWebhookEventPublisher, WebhookEventCaptureService>();

            // Phase 2 delivery model repositories
            services.AddTransient<IWebhookEndpointRepository, WebhookEndpointRepository>();
            services.AddTransient<IWebhookSubscriptionRepository, WebhookSubscriptionRepository>();
            services.AddTransient<IWebhookDeliveryRepository, WebhookDeliveryRepository>();
            services.AddTransient<IWebhookDeliveryAttemptRepository, WebhookDeliveryAttemptRepository>();
            services.AddTransient<IWebhookEndpointService, WebhookEndpointService>();
            services.AddTransient<IWebhookSubscriptionService, WebhookSubscriptionService>();
        }
    }
}
