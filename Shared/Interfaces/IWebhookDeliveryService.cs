using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace StudioElf.Module.WebhookHub.Services
{
    /// <summary>
    /// Site-scoped delivery and attempt status for administration.
    /// </summary>
    public interface IWebhookDeliveryService
    {
        Task<List<Models.WebhookDelivery>> GetDeliveriesAsync(
            int moduleId,
            CancellationToken cancellationToken = default);

        Task<List<Models.WebhookDeliveryAttempt>> GetAttemptsAsync(
            int webhookDeliveryId,
            int moduleId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Requeues an eligible failed delivery for manual retry while preserving its
        /// attempt history and original event identity.
        /// </summary>
        Task<Models.WebhookDelivery> RetryDeliveryAsync(
            int webhookDeliveryId,
            int moduleId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Permanently deletes all delivery history (deliveries and attempts) for the
        /// current site. Captured events, subscriptions and endpoints are preserved.
        /// </summary>
        Task<int> ClearDeliveriesAsync(
            int moduleId,
            CancellationToken cancellationToken = default);
    }
}
