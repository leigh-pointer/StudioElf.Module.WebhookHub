using System;
using System.Threading;
using System.Threading.Tasks;
using StudioElf.Module.WebhookHubExamples.Business.Events;
using StudioElf.WebhookHub.Abstractions;

namespace StudioElf.Module.WebhookHubExamples.Business
{
    /// <summary>
    /// Example business service that publishes events after successful operations.
    /// </summary>
    /// <remarks>
    /// Persistence of the business operation and event capture are not one transaction.
    /// Webhook Hub does not provide a transactional outbox with the publishing module's
    /// business transaction. The business operation completes before the event is
    /// published. If publishing fails, the business operation is not rolled back and the
    /// event may not be captured; callers should apply their own retry or compensation
    /// strategy where required.
    /// </remarks>
    public sealed class HelpdeskTicketService
    {
        private readonly IWebhookEventPublisher _eventPublisher;
        private readonly int? _moduleId;

        public HelpdeskTicketService(IWebhookEventPublisher eventPublisher, int? moduleId = null)
        {
            ArgumentNullException.ThrowIfNull(eventPublisher);
            _eventPublisher = eventPublisher;
            _moduleId = moduleId;
        }

        /// <summary>
        /// Creates a ticket and publishes <see cref="TicketCreatedEvent"/> after success.
        /// </summary>
        public async Task CreateTicketAsync(
            int ticketId,
            string subject,
            CancellationToken cancellationToken = default)
        {
            if (ticketId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(ticketId), "A ticket id is required.");
            }

            if (string.IsNullOrWhiteSpace(subject))
            {
                throw new ArgumentException("A subject is required.", nameof(subject));
            }

            cancellationToken.ThrowIfCancellationRequested();

            // Business persistence would happen here. Validation failures above occur
            // before this point and therefore publish no event.
            var createdUtc = DateTime.UtcNow;

            var payload = new TicketCreatedEvent
            {
                TicketId = ticketId,
                Subject = subject.Trim(),
                Priority = "Normal",
                CreatedUtc = createdUtc
            };

            await PublishAsync(payload, cancellationToken);
        }

        /// <summary>
        /// Closes a ticket and publishes <see cref="TicketClosedEvent"/> after success.
        /// </summary>
        public async Task CloseTicketAsync(
            int ticketId,
            string resolution,
            CancellationToken cancellationToken = default)
        {
            if (ticketId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(ticketId), "A ticket id is required.");
            }

            cancellationToken.ThrowIfCancellationRequested();

            // Business state transition would happen here.
            var payload = new TicketClosedEvent
            {
                TicketId = ticketId,
                Resolution = (resolution ?? string.Empty).Trim(),
                ClosedUtc = DateTime.UtcNow
            };

            await PublishAsync(payload, cancellationToken);
        }

        private Task PublishAsync<TEvent>(TEvent payload, CancellationToken cancellationToken)
            where TEvent : class
        {
            if (_moduleId.HasValue)
            {
                return _eventPublisher.PublishAsync(
                    payload,
                    new WebhookEventPublishContext { ModuleId = _moduleId.Value },
                    cancellationToken);
            }

            return _eventPublisher.PublishAsync(payload, cancellationToken);
        }
    }
}
