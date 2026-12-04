using System;
using System.Threading;
using System.Threading.Tasks;
using StudioElf.WebhookHub.Abstractions;

namespace StudioElf.Module.WebhookHubExample
{
    /// <summary>
    /// Example business service that publishes an event through the Hub abstraction.
    /// </summary>
    /// <remarks>
    /// This class references only <c>StudioElf.WebhookHub.Abstractions</c>. It must not
    /// reference Hub internals, repositories or persistence.
    /// </remarks>
    public sealed class ContactService
    {
        private readonly IWebhookEventPublisher _eventPublisher;

        /// <summary>
        /// Initialises a new contact service.
        /// </summary>
        /// <param name="eventPublisher">The Hub event publishing abstraction.</param>
        public ContactService(IWebhookEventPublisher eventPublisher)
        {
            ArgumentNullException.ThrowIfNull(eventPublisher);
            _eventPublisher = eventPublisher;
        }

        /// <summary>
        /// Creates a contact and publishes a <see cref="ContactCreatedEvent"/>.
        /// </summary>
        /// <param name="contactId">The created contact identifier.</param>
        /// <param name="email">The contact email address.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        public async Task CreateContactAsync(
            int contactId,
            string email,
            CancellationToken cancellationToken = default)
        {
            // Persisting the contact is the responsibility of the publishing module and
            // is intentionally omitted from this illustrative example.
            await _eventPublisher.PublishAsync(
                new ContactCreatedEvent
                {
                    ContactId = contactId,
                    Email = email
                },
                cancellationToken);
        }
    }
}
