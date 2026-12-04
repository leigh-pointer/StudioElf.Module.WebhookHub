using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using Oqtane.Services;
using Oqtane.Shared;

namespace StudioElf.Module.WebhookHub.Services
{

    public class ClientWebhookHubService : ServiceBase, IWebhookHubService
    {
        public ClientWebhookHubService(HttpClient http, SiteState siteState) : base(http, siteState) { }

        private string Apiurl => CreateApiUrl("WebhookHub");

        public async Task<List<Models.WebhookHub>> GetWebhookHubsAsync(int ModuleId)
        {
            List<Models.WebhookHub> WebhookHubs = await GetJsonAsync<List<Models.WebhookHub>>(CreateAuthorizationPolicyUrl($"{Apiurl}?moduleid={ModuleId}", EntityNames.Module, ModuleId), Enumerable.Empty<Models.WebhookHub>().ToList());
            return WebhookHubs.OrderBy(item => item.Name).ToList();
        }

        public async Task<Models.WebhookHub> GetWebhookHubAsync(int WebhookHubId, int ModuleId)
        {
            return await GetJsonAsync<Models.WebhookHub>(CreateAuthorizationPolicyUrl($"{Apiurl}/{WebhookHubId}/{ModuleId}", EntityNames.Module, ModuleId));
        }

        public async Task<Models.WebhookHub> AddWebhookHubAsync(Models.WebhookHub WebhookHub)
        {
            return await PostJsonAsync<Models.WebhookHub>(CreateAuthorizationPolicyUrl($"{Apiurl}", EntityNames.Module, WebhookHub.ModuleId), WebhookHub);
        }

        public async Task<Models.WebhookHub> UpdateWebhookHubAsync(Models.WebhookHub WebhookHub)
        {
            return await PutJsonAsync<Models.WebhookHub>(CreateAuthorizationPolicyUrl($"{Apiurl}/{WebhookHub.WebhookHubId}", EntityNames.Module, WebhookHub.ModuleId), WebhookHub);
        }

        public async Task DeleteWebhookHubAsync(int WebhookHubId, int ModuleId)
        {
            await DeleteAsync(CreateAuthorizationPolicyUrl($"{Apiurl}/{WebhookHubId}/{ModuleId}", EntityNames.Module, ModuleId));
        }
    }
}
