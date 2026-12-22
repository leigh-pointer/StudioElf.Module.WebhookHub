using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Oqtane.Services;
using Oqtane.Shared;

namespace StudioElf.Module.WebhookHub.Services
{
    public class ClientWebhookSubscriptionService : ServiceBase, IWebhookSubscriptionService
    {
        public ClientWebhookSubscriptionService(HttpClient http, SiteState siteState) : base(http, siteState) { }

        private string Apiurl => CreateApiUrl("WebhookSubscription");

        public async Task<List<Models.WebhookSubscription>> GetSubscriptionsAsync(
            int ModuleId,
            CancellationToken cancellationToken = default)
        {
            var subscriptions = await GetJsonAsync<List<Models.WebhookSubscription>>(
                CreateAuthorizationPolicyUrl($"{Apiurl}?moduleid={ModuleId}", EntityNames.Module, ModuleId),
                Enumerable.Empty<Models.WebhookSubscription>().ToList());

            return subscriptions.OrderBy(item => item.EventType).ThenBy(item => item.WebhookSubscriptionId).ToList();
        }

        public async Task<Models.WebhookSubscription> GetSubscriptionAsync(
            int WebhookSubscriptionId,
            int ModuleId,
            CancellationToken cancellationToken = default)
        {
            return await GetJsonAsync<Models.WebhookSubscription>(
                CreateAuthorizationPolicyUrl($"{Apiurl}/{WebhookSubscriptionId}/{ModuleId}", EntityNames.Module, ModuleId));
        }

        public async Task<List<string>> GetRegisteredEventTypesAsync(
            int ModuleId,
            CancellationToken cancellationToken = default)
        {
            return await GetJsonAsync<List<string>>(
                CreateAuthorizationPolicyUrl($"{Apiurl}/events?moduleid={ModuleId}", EntityNames.Module, ModuleId),
                new List<string>());
        }

        public async Task<List<Models.WebhookEventTypeInfo>> GetEventTypesAsync(
            int ModuleId,
            CancellationToken cancellationToken = default)
        {
            return await GetJsonAsync<List<Models.WebhookEventTypeInfo>>(
                CreateAuthorizationPolicyUrl($"{Apiurl}/types?moduleid={ModuleId}", EntityNames.Module, ModuleId),
                new List<Models.WebhookEventTypeInfo>());
        }

        public async Task<Models.WebhookSubscription> AddSubscriptionAsync(
            Models.WebhookSubscription subscription,
            int ModuleId,
            CancellationToken cancellationToken = default)
        {
            return await PostJsonAsync<Models.WebhookSubscription>(
                CreateAuthorizationPolicyUrl($"{Apiurl}?moduleid={ModuleId}", EntityNames.Module, ModuleId),
                subscription);
        }

        public async Task<Models.WebhookSubscription> UpdateSubscriptionAsync(
            Models.WebhookSubscription subscription,
            int ModuleId,
            CancellationToken cancellationToken = default)
        {
            return await PutJsonAsync<Models.WebhookSubscription>(
                CreateAuthorizationPolicyUrl($"{Apiurl}/{subscription.WebhookSubscriptionId}?moduleid={ModuleId}", EntityNames.Module, ModuleId),
                subscription);
        }

        public async Task DeleteSubscriptionAsync(
            int WebhookSubscriptionId,
            int ModuleId,
            CancellationToken cancellationToken = default)
        {
            await DeleteAsync(
                CreateAuthorizationPolicyUrl($"{Apiurl}/{WebhookSubscriptionId}/{ModuleId}", EntityNames.Module, ModuleId));
        }
    }
}
