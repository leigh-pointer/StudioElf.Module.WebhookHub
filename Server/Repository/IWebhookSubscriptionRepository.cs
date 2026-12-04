using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace StudioElf.Module.WebhookHub.Repository
{
    /// <summary>
    /// Persistence access for webhook subscriptions. All reads are site-scoped.
    /// </summary>
    public interface IWebhookSubscriptionRepository
    {
        Task<IEnumerable<Models.WebhookSubscription>> GetSubscriptionsAsync(
            int siteId,
            CancellationToken cancellationToken = default);

        Task<Models.WebhookSubscription> GetSubscriptionAsync(
            int webhookSubscriptionId,
            int siteId,
            CancellationToken cancellationToken = default);

        Task<IEnumerable<Models.WebhookSubscription>> GetEnabledSubscriptionsAsync(
            int siteId,
            string eventType,
            CancellationToken cancellationToken = default);

        Task<Models.WebhookSubscription> AddSubscriptionAsync(
            Models.WebhookSubscription subscription,
            CancellationToken cancellationToken = default);

        Task<Models.WebhookSubscription> UpdateSubscriptionAsync(
            Models.WebhookSubscription subscription,
            CancellationToken cancellationToken = default);

        Task DeleteSubscriptionAsync(
            int webhookSubscriptionId,
            int siteId,
            CancellationToken cancellationToken = default);
    }
}
