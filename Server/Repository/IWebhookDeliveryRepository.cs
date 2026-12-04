using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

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
    }
}
