using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using StudioElf.Module.WebhookHub.Enums;

namespace StudioElf.Module.WebhookHub.Repository
{
    /// <summary>
    /// Persistence access for webhook delivery records. All reads are site-scoped.
    /// </summary>
    public interface IWebhookDeliveryRepository
    {
        Task<IEnumerable<Models.WebhookDelivery>> GetDeliveriesAsync(
            int siteId,
            CancellationToken cancellationToken = default);

        Task<Models.WebhookDelivery> GetDeliveryAsync(
            int webhookDeliveryId,
            int siteId,
            CancellationToken cancellationToken = default);

        Task<Models.WebhookDelivery> AddDeliveryAsync(
            Models.WebhookDelivery delivery,
            CancellationToken cancellationToken = default);

        Task<Models.WebhookDelivery> UpdateDeliveryAsync(
            Models.WebhookDelivery delivery,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Atomically claims eligible Pending deliveries, due RetryScheduled deliveries
        /// and Processing deliveries with expired leases. Each claimed delivery receives
        /// a new unique lease.
        /// </summary>
        Task<IReadOnlyCollection<Models.WebhookDelivery>> ClaimDeliveriesAsync(
            int batchSize,
            TimeSpan leaseDuration,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Completes a claimed delivery only when the caller still owns the active lease.
        /// </summary>
        Task<bool> CompleteDeliveryAsync(
            int webhookDeliveryId,
            Guid leaseId,
            WebhookDeliveryStatus status,
            int? statusCode,
            string error,
            string failureCategory,
            DateTime lastAttemptUtc,
            DateTime? completedUtc,
            DateTime nextAttemptUtc,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Atomically moves a failed delivery back to RetryScheduled for manual retry.
        /// Returns false when the delivery is not failed for the requested site or was
        /// already requeued by another request.
        /// </summary>
        Task<bool> RequeueFailedDeliveryAsync(
            int webhookDeliveryId,
            int siteId,
            DateTime nextAttemptUtc,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Permanently deletes all delivery records and delivery attempts for the specified
        /// site. Captured events, subscriptions and endpoints are not affected.
        /// Returns the number of deleted deliveries.
        /// </summary>
        Task<int> ClearDeliveriesAsync(
            int siteId,
            CancellationToken cancellationToken = default);
    }
}
