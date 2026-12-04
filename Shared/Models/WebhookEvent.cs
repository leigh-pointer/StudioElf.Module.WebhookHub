using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Oqtane.Models;

namespace StudioElf.Module.WebhookHub.Models
{
    /// <summary>
    /// A captured Webhook Hub event.
    /// </summary>
    /// <remarks>
    /// The entity stores the event envelope and serialised payload. Delivery state is
    /// intentionally absent in Phase 1 and will be introduced by the Phase 2 outbox.
    /// </remarks>
    [Table("StudioElfWebhookHubEvent")]
    public class WebhookEvent : ModelBase
    {
        [Key]
        public int WebhookEventId { get; set; }

        /// <summary>
        /// The unique event identity used to correlate deliveries.
        /// </summary>
        public Guid EventId { get; set; }

        /// <summary>
        /// The stable registered event type name.
        /// </summary>
        [MaxLength(200)]
        public string EventType { get; set; }

        /// <summary>
        /// The UTC timestamp of the original business event.
        /// </summary>
        public DateTime OccurredUtc { get; set; }

        /// <summary>
        /// The originating Oqtane site.
        /// </summary>
        public int SiteId { get; set; }

        /// <summary>
        /// The originating Oqtane module, where applicable.
        /// </summary>
        public int? ModuleId { get; set; }

        /// <summary>
        /// The payload schema version.
        /// </summary>
        public int SchemaVersion { get; set; }

        /// <summary>
        /// The serialised event payload as JSON.
        /// </summary>
        public string Payload { get; set; }
    }
}
