using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace StudioElf.Module.WebhookHub.Services
{
    /// <summary>
    /// Site-scoped administration of event subscriptions.
    /// </summary>
    public interface IWebhookSubscriptionService
    {
        Task<List<Models.WebhookSubscription>> GetSubscriptionsAsync(
            int moduleId,
            CancellationToken cancellationToken = default);

        Task<Models.WebhookSubscription> GetSubscriptionAsync(
            int webhookSubscriptionId,
            int moduleId,
            CancellationToken cancellationToken = default);

        Task<List<string>> GetRegisteredEventTypesAsync(
            int moduleId,
            CancellationToken cancellationToken = default);

        Task<List<Models.WebhookEventTypeInfo>> GetEventTypesAsync(
            int moduleId,
            CancellationToken cancellationToken = default);

        Task<Models.WebhookSubscription> AddSubscriptionAsync(
            Models.WebhookSubscription subscription,
            int moduleId,
            CancellationToken cancellationToken = default);

        Task<Models.WebhookSubscription> UpdateSubscriptionAsync(
            Models.WebhookSubscription subscription,
            int moduleId,
            CancellationToken cancellationToken = default);

        Task DeleteSubscriptionAsync(
            int webhookSubscriptionId,
            int moduleId,
            CancellationToken cancellationToken = default);
    }
}
