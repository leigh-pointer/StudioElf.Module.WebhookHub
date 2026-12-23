using System;
using System.Linq;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Oqtane.Infrastructure;
using StudioElf.Module.WebhookHub.Administration;
using StudioElf.Module.WebhookHub.Delivery;
using StudioElf.Module.WebhookHub.Events;
using StudioElf.Module.WebhookHub.Repository;
using StudioElf.Module.WebhookHub.Security;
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
            services.AddTransient<IWebhookDeliveryService, WebhookDeliveryService>();

            // Phase 2.3 background delivery engine
            services.AddSingleton(sp => WebhookDeliveryWorkerOptions.FromConfiguration(sp.GetService<IConfigurationRoot>()));
            services.AddSingleton(sp => WebhookSecurityOptions.FromConfiguration(sp.GetService<IConfigurationRoot>()));
            services.AddSingleton(sp => WebhookAdministrationOptions.FromConfiguration(sp.GetService<IConfigurationRoot>()));
            services.AddSingleton<IWebhookDestinationValidator>(sp =>
            {
                var security = sp.GetRequiredService<WebhookSecurityOptions>();
                return new WebhookDestinationValidator(null, new WebhookDestinationPolicy(security.AllowedPorts, security.RequireHttps));
            });
            services.AddSingleton<IWebhookSecretProtector, DataProtectionWebhookSecretProtector>();
            services.AddTransient<IWebhookHttpTransport, WebhookHttpTransport>();
            services.AddSingleton<WebhookRetryPolicy>();
            services.AddTransient<IWebhookDeliveryProcessor, WebhookDeliveryProcessor>();
            services.AddHttpClient(WebhookHttpClient.Name)
                .ConfigurePrimaryHttpMessageHandler(sp => WebhookHttpClient.CreateHandler(sp.GetRequiredService<IWebhookDestinationValidator>()));

            // Oqtane auto-registers IHostedService types found in module assemblies. Only
            // register explicitly when auto-registration has not already added the worker.
            if (!services.Any(item => item.ServiceType == typeof(IHostedService) && item.ImplementationType == typeof(WebhookDeliveryWorker)))
            {
                services.AddHostedService<WebhookDeliveryWorker>();
            }
        }
    }
}
