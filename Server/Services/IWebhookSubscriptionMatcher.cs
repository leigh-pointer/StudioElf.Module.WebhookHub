using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using StudioElf.Module.WebhookHub.Events;

namespace StudioElf.Module.WebhookHub.Services
{
    /// <summary>
    /// Matches a captured event to enabled subscriptions and prepares delivery records.
    /// </summary>
    public interface IWebhookSubscriptionMatcher
    {
        /// <summary>
        /// Creates one pending delivery record for each enabled subscription and endpoint
        /// that matches the event's site and event type.
        /// </summary>
        Task<IReadOnlyCollection<Models.WebhookDelivery>> MatchAsync(
            WebhookEventEnvelope envelope,
            CancellationToken cancellationToken = default);
    }
}
