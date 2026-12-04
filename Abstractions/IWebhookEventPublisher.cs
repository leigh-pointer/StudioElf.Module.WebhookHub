using System.Threading;
using System.Threading.Tasks;

namespace StudioElf.WebhookHub.Abstractions
{
    /// <summary>
    /// Publishes business events to StudioElf Webhook Hub.
    /// </summary>
    /// <remarks>
    /// This contract is intentionally independent of the Hub implementation. A publishing
    /// module must only reference this assembly and must not need endpoint, subscription,
    /// delivery or persistence configuration.
    /// </remarks>
    public interface IWebhookEventPublisher
    {
        /// <summary>
        /// Publishes an event using the ambient Oqtane site context.
        /// </summary>
        /// <typeparam name="TEvent">The registered event payload type.</typeparam>
        /// <param name="eventData">The event payload. The payload must be serialisable.</param>
        /// <param name="cancellationToken">Cancels the publishing operation.</param>
        /// <returns>A task that completes when the Hub has captured the event.</returns>
        /// <exception cref="System.InvalidOperationException">
        /// The event type is not registered or no site context is available.
        /// </exception>
        /// <exception cref="System.OperationCanceledException">The operation was cancelled.</exception>
        Task PublishAsync<TEvent>(
            TEvent eventData,
            CancellationToken cancellationToken = default)
            where TEvent : class;

        /// <summary>
        /// Publishes an event with additional publishing context.
        /// </summary>
        /// <typeparam name="TEvent">The registered event payload type.</typeparam>
        /// <param name="eventData">The event payload. The payload must be serialisable.</param>
        /// <param name="context">Additional context supplied by the publishing module.</param>
        /// <param name="cancellationToken">Cancels the publishing operation.</param>
        /// <returns>A task that completes when the Hub has captured the event.</returns>
        /// <exception cref="System.InvalidOperationException">
        /// The event type is not registered or no site context is available.
        /// </exception>
        /// <exception cref="System.OperationCanceledException">The operation was cancelled.</exception>
        Task PublishAsync<TEvent>(
            TEvent eventData,
            WebhookEventPublishContext context,
            CancellationToken cancellationToken = default)
            where TEvent : class;
    }
}
