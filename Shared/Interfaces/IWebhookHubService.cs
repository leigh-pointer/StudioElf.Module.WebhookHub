using System.Collections.Generic;
using System.Threading.Tasks;

namespace StudioElf.Module.WebhookHub.Services
{
    public interface IWebhookHubService 
    {
        Task<List<Models.WebhookHub>> GetWebhookHubsAsync(int ModuleId);

        Task<Models.WebhookHub> GetWebhookHubAsync(int WebhookHubId, int ModuleId);

        Task<Models.WebhookHub> AddWebhookHubAsync(Models.WebhookHub WebhookHub);

        Task<Models.WebhookHub> UpdateWebhookHubAsync(Models.WebhookHub WebhookHub);

        Task DeleteWebhookHubAsync(int WebhookHubId, int ModuleId);
    }
}
