using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace StudioElf.Module.WebhookHub.Repository
{
    /// <summary>
    /// Persistence access for captured Webhook Hub events.
    /// </summary>
    /// <remarks>
    /// Reads are always scoped by Oqtane site. Writes require the caller to supply the
    /// site captured from the ambient platform context. All persistence operations are
    /// asynchronous and honour cancellation.
    /// </remarks>
    public interface IWebhookEventRepository
    {
        /// <summary>
        /// Persists a captured event.
        /// </summary>
        Task<Models.WebhookEvent> AddEventAsync(
            Models.WebhookEvent webhookEvent,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Persists a captured event and its scheduled delivery records atomically.
        /// </summary>
        Task<Models.WebhookEvent> AddEventWithDeliveriesAsync(
            Models.WebhookEvent webhookEvent,
            IEnumerable<Models.WebhookDelivery> deliveries,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves a captured event by its unique identity within a site.
        /// </summary>
        Task<Models.WebhookEvent> GetEventAsync(
            Guid eventId,
            int siteId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves captured events for a site, newest first.
        /// </summary>
        Task<IEnumerable<Models.WebhookEvent>> GetEventsAsync(
            int siteId,
            CancellationToken cancellationToken = default);
    }
}
