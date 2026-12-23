using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Oqtane.Models;
using StudioElf.Module.WebhookHub.Enums;

namespace StudioElf.Module.WebhookHub.Models
{
    /// <summary>
    /// One event scheduled for delivery to one subscription.
    /// </summary>
    [Table("StudioElfWebhookHubDelivery")]
    public class WebhookDelivery : ModelBase
    {
        [Key]
        public int WebhookDeliveryId { get; set; }

        /// <summary>
        /// The owning Oqtane site.
        /// </summary>
        public int SiteId { get; set; }

        /// <summary>
        /// The original event identity.
        /// </summary>
        public Guid EventId { get; set; }

        /// <summary>
        /// The matching subscription.
        /// </summary>
        public int WebhookSubscriptionId { get; set; }

        /// <summary>
        /// Destination snapshot captured when the delivery was created.
        /// </summary>
        [MaxLength(2000)]
        public string DestinationUrl { get; set; }

        /// <summary>
        /// Current delivery state.
        /// </summary>
        public WebhookDeliveryStatus Status { get; set; }

        /// <summary>
        /// Number of attempts made so far.
        /// </summary>
        public int AttemptCount { get; set; }

        /// <summary>
        /// Earliest UTC time of the next attempt.
        /// </summary>
        public DateTime NextAttemptUtc { get; set; }

        /// <summary>
        /// UTC time of the most recent attempt.
        /// </summary>
        public DateTime? LastAttemptUtc { get; set; }

        /// <summary>
        /// UTC time the delivery completed successfully.
        /// </summary>
        public DateTime? CompletedUtc { get; set; }

        /// <summary>
        /// UTC expiry of the current processing lease.
        /// </summary>
        public DateTime? LeaseUntilUtc { get; set; }

        /// <summary>
        /// Unique processing ownership token.
        /// </summary>
        public Guid? LeaseId { get; set; }

        /// <summary>
        /// Most recent HTTP response status, when available.
        /// </summary>
        public int? LastStatusCode { get; set; }

        /// <summary>
        /// Sanitised information about the most recent failure.
        /// </summary>
        [MaxLength(4000)]
        public string LastError { get; set; }

        /// <summary>
        /// Sanitised failure category for the most recent failure.
        /// </summary>
        [MaxLength(50)]
        public string LastFailureCategory { get; set; }

        /// <summary>
        /// Event type for display; populated by administration queries.
        /// </summary>
        [NotMapped]
        public string EventType { get; set; }

        /// <summary>
        /// Endpoint name for display; populated by administration queries.
        /// </summary>
        [NotMapped]
        public string EndpointName { get; set; }

        /// <summary>
        /// Publisher metadata registered for the event type; populated by administration queries.
        /// </summary>
        [NotMapped]
        public string Publisher { get; set; }

        /// <summary>
        /// Originating Oqtane module from the captured event, where applicable.
        /// </summary>
        [NotMapped]
        public int? ModuleId { get; set; }

        /// <summary>
        /// UTC occurrence time of the captured event.
        /// </summary>
        [NotMapped]
        public DateTime? OccurredUtc { get; set; }

        /// <summary>
        /// Schema version of the captured event.
        /// </summary>
        [NotMapped]
        public int? SchemaVersion { get; set; }

        /// <summary>
        /// Reference entity name parsed from a supported reference-only payload.
        /// </summary>
        [NotMapped]
        public string EntityName { get; set; }

        /// <summary>
        /// Reference entity identifier parsed from a supported reference-only payload.
        /// </summary>
        [NotMapped]
        public int? EntityId { get; set; }

        /// <summary>
        /// Reference action parsed from a supported reference-only payload.
        /// </summary>
        [NotMapped]
        public string Action { get; set; }

        /// <summary>
        /// Serialised event payload JSON. Populated only when payload inspection is
        /// explicitly enabled and the caller has the ViewDiagnostics capability.
        /// </summary>
        [NotMapped]
        public string Payload { get; set; }
    }
}
