using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Oqtane.Services;
using Oqtane.Shared;

namespace StudioElf.Module.WebhookHub.Services
{
    public class ClientWebhookEndpointService : ServiceBase, IWebhookEndpointService
    {
        public ClientWebhookEndpointService(HttpClient http, SiteState siteState) : base(http, siteState) { }

        private string Apiurl => CreateApiUrl("WebhookEndpoint");

        public async Task<List<Models.WebhookEndpoint>> GetEndpointsAsync(
            int ModuleId,
            CancellationToken cancellationToken = default)
        {
            var endpoints = await GetJsonAsync<List<Models.WebhookEndpoint>>(
                CreateAuthorizationPolicyUrl($"{Apiurl}?moduleid={ModuleId}", EntityNames.Module, ModuleId),
                Enumerable.Empty<Models.WebhookEndpoint>().ToList());

            return endpoints.OrderBy(item => item.Name).ToList();
        }

        public async Task<Models.WebhookEndpoint> GetEndpointAsync(
            int WebhookEndpointId,
            int ModuleId,
            CancellationToken cancellationToken = default)
        {
            return await GetJsonAsync<Models.WebhookEndpoint>(
                CreateAuthorizationPolicyUrl($"{Apiurl}/{WebhookEndpointId}/{ModuleId}", EntityNames.Module, ModuleId));
        }

        public async Task<Models.WebhookEndpoint> AddEndpointAsync(
            Models.WebhookEndpoint endpoint,
            int ModuleId,
            CancellationToken cancellationToken = default)
        {
            return await PostJsonAsync<Models.WebhookEndpoint>(
                CreateAuthorizationPolicyUrl($"{Apiurl}?moduleid={ModuleId}", EntityNames.Module, ModuleId),
                endpoint);
        }

        public async Task<Models.WebhookEndpoint> UpdateEndpointAsync(
            Models.WebhookEndpoint endpoint,
            int ModuleId,
            CancellationToken cancellationToken = default)
        {
            return await PutJsonAsync<Models.WebhookEndpoint>(
                CreateAuthorizationPolicyUrl($"{Apiurl}/{endpoint.WebhookEndpointId}?moduleid={ModuleId}", EntityNames.Module, ModuleId),
                endpoint);
        }

        public async Task DeleteEndpointAsync(
            int WebhookEndpointId,
            int ModuleId,
            CancellationToken cancellationToken = default)
        {
            await DeleteAsync(
                CreateAuthorizationPolicyUrl($"{Apiurl}/{WebhookEndpointId}/{ModuleId}", EntityNames.Module, ModuleId));
        }

        public async Task<Models.WebhookEndpointSecretResult> RotateSecretAsync(
            int WebhookEndpointId,
            int ModuleId,
            CancellationToken cancellationToken = default)
        {
            return await PostJsonAsync<object, Models.WebhookEndpointSecretResult>(
                CreateAuthorizationPolicyUrl($"{Apiurl}/{WebhookEndpointId}/secret/{ModuleId}", EntityNames.Module, ModuleId),
                new object());
        }

        public async Task<Models.WebhookEndpointTestResult> TestEndpointAsync(
            int WebhookEndpointId,
            int ModuleId,
            CancellationToken cancellationToken = default)
        {
            return await PostJsonAsync<object, Models.WebhookEndpointTestResult>(
                CreateAuthorizationPolicyUrl($"{Apiurl}/{WebhookEndpointId}/test/{ModuleId}", EntityNames.Module, ModuleId),
                new object());
        }
    }
}
