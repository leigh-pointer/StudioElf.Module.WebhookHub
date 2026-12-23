using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Oqtane.Services;
using Oqtane.Shared;

namespace StudioElf.Module.WebhookHub.Services
{
    public class ClientWebhookDeliveryService : ServiceBase, IWebhookDeliveryService
    {
        public ClientWebhookDeliveryService(HttpClient http, SiteState siteState) : base(http, siteState) { }

        private string Apiurl => CreateApiUrl("WebhookDelivery");

        public async Task<List<Models.WebhookDelivery>> GetDeliveriesAsync(
            int ModuleId,
            CancellationToken cancellationToken = default)
        {
            return await GetJsonAsync<List<Models.WebhookDelivery>>(
                CreateAuthorizationPolicyUrl($"{Apiurl}?moduleid={ModuleId}", EntityNames.Module, ModuleId),
                new List<Models.WebhookDelivery>());
        }

        public async Task<List<Models.WebhookDeliveryAttempt>> GetAttemptsAsync(
            int WebhookDeliveryId,
            int ModuleId,
            CancellationToken cancellationToken = default)
        {
            return await GetJsonAsync<List<Models.WebhookDeliveryAttempt>>(
                CreateAuthorizationPolicyUrl($"{Apiurl}/{WebhookDeliveryId}/attempts/{ModuleId}", EntityNames.Module, ModuleId),
                new List<Models.WebhookDeliveryAttempt>());
        }

        public async Task<Models.WebhookDelivery> RetryDeliveryAsync(
            int WebhookDeliveryId,
            int ModuleId,
            CancellationToken cancellationToken = default)
        {
            return await PostJsonAsync<object, Models.WebhookDelivery>(
                CreateAuthorizationPolicyUrl($"{Apiurl}/{WebhookDeliveryId}/retry/{ModuleId}", EntityNames.Module, ModuleId),
                new object());
        }

        public async Task<int> ClearDeliveriesAsync(
            int ModuleId,
            CancellationToken cancellationToken = default)
        {
            return await PostJsonAsync<object, int>(
                CreateAuthorizationPolicyUrl($"{Apiurl}/clear/{ModuleId}", EntityNames.Module, ModuleId),
                new object());
        }
    }
}
