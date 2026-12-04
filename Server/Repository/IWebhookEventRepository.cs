using System;
using System.Collections.Generic;

namespace StudioElf.Module.WebhookHub.Repository
{
    /// <summary>
    /// Persistence access for captured Webhook Hub events.
    /// </summary>
    /// <remarks>
    /// Reads are always scoped by Oqtane site. Writes require the caller to supply the
    /// site captured from the ambient platform context.
    /// </remarks>
    public interface IWebhookEventRepository
    {
        /// <summary>
        /// Persists a captured event.
        /// </summary>
        Models.WebhookEvent AddEvent(Models.WebhookEvent webhookEvent);

        /// <summary>
        /// Retrieves a captured event by its unique identity within a site.
        /// </summary>
        Models.WebhookEvent GetEvent(Guid eventId, int siteId);

        /// <summary>
        /// Retrieves captured events for a site, newest first.
        /// </summary>
        IEnumerable<Models.WebhookEvent> GetEvents(int siteId);
    }
}
