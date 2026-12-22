using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace StudioElf.Module.WebhookHub.Services
{
    /// <summary>
    /// Read-only, site-scoped delivery and attempt status for administration.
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
    }
}
