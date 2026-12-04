using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace StudioElf.Module.WebhookHub.Repository
{
    /// <summary>
    /// Persistence access for webhook delivery attempts. Reads are site-scoped.
    /// </summary>
    public interface IWebhookDeliveryAttemptRepository
    {
        Task<IEnumerable<Models.WebhookDeliveryAttempt>> GetAttemptsAsync(
            int webhookDeliveryId,
            int siteId,
            CancellationToken cancellationToken = default);

        Task<Models.WebhookDeliveryAttempt> AddAttemptAsync(
            Models.WebhookDeliveryAttempt attempt,
            CancellationToken cancellationToken = default);
    }
}
