using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace StudioElf.Module.WebhookHub.Services
{
    /// <summary>
    /// Site-scoped administration of webhook endpoints.
    /// </summary>
    public interface IWebhookEndpointService
    {
        Task<List<Models.WebhookEndpoint>> GetEndpointsAsync(
            int moduleId,
            CancellationToken cancellationToken = default);

        Task<Models.WebhookEndpoint> GetEndpointAsync(
            int webhookEndpointId,
            int moduleId,
            CancellationToken cancellationToken = default);

        Task<Models.WebhookEndpoint> AddEndpointAsync(
            Models.WebhookEndpoint endpoint,
            int moduleId,
            CancellationToken cancellationToken = default);

        Task<Models.WebhookEndpoint> UpdateEndpointAsync(
            Models.WebhookEndpoint endpoint,
            int moduleId,
            CancellationToken cancellationToken = default);

        Task DeleteEndpointAsync(
            int webhookEndpointId,
            int moduleId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Generates or rotates the endpoint signing secret. The plaintext secret is
        /// returned once and is never retrievable again.
        /// </summary>
        Task<Models.WebhookEndpointSecretResult> RotateSecretAsync(
            int webhookEndpointId,
            int moduleId,
            CancellationToken cancellationToken = default);
    }
}
