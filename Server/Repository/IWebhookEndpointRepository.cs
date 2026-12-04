using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace StudioElf.Module.WebhookHub.Repository
{
    /// <summary>
    /// Persistence access for webhook endpoints. All reads are site-scoped.
    /// </summary>
    public interface IWebhookEndpointRepository
    {
        Task<IEnumerable<Models.WebhookEndpoint>> GetEndpointsAsync(
            int siteId,
            CancellationToken cancellationToken = default);

        Task<Models.WebhookEndpoint> GetEndpointAsync(
            int webhookEndpointId,
            int siteId,
            CancellationToken cancellationToken = default);

        Task<Models.WebhookEndpoint> AddEndpointAsync(
            Models.WebhookEndpoint endpoint,
            CancellationToken cancellationToken = default);

        Task<Models.WebhookEndpoint> UpdateEndpointAsync(
            Models.WebhookEndpoint endpoint,
            CancellationToken cancellationToken = default);

        Task DeleteEndpointAsync(
            int webhookEndpointId,
            int siteId,
            CancellationToken cancellationToken = default);
    }
}
