using System.Threading;
using System.Threading.Tasks;

namespace StudioElf.Module.WebhookHub.Delivery
{
    /// <summary>
    /// Claims and processes one batch of deliveries for the current tenant context.
    /// </summary>
    public interface IWebhookDeliveryProcessor
    {
        /// <summary>
        /// Claims up to <paramref name="batchSize"/> eligible deliveries and processes
        /// them sequentially. Returns the number of deliveries claimed.
        /// </summary>
        Task<int> ProcessBatchAsync(int batchSize, CancellationToken cancellationToken = default);
    }
}
