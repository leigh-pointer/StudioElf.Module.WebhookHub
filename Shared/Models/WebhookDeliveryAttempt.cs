using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Oqtane.Models;

namespace StudioElf.Module.WebhookHub.Models
{
    /// <summary>
    /// One HTTP attempt for a webhook delivery.
    /// </summary>
    [Table("StudioElfWebhookHubDeliveryAttempt")]
    public class WebhookDeliveryAttempt : ModelBase
    {
        [Key]
        public int WebhookDeliveryAttemptId { get; set; }

        /// <summary>
        /// The owning Oqtane site.
        /// </summary>
        public int SiteId { get; set; }

        /// <summary>
        /// The parent delivery.
        /// </summary>
        public int WebhookDeliveryId { get; set; }

        /// <summary>
        /// Sequential attempt number.
        /// </summary>
        public int AttemptNumber { get; set; }

        /// <summary>
        /// UTC time the attempt started.
        /// </summary>
        public DateTime StartedUtc { get; set; }

        /// <summary>
        /// UTC time the attempt completed.
        /// </summary>
        public DateTime? CompletedUtc { get; set; }

        /// <summary>
        /// Request duration in milliseconds.
        /// </summary>
        public int DurationMilliseconds { get; set; }

        /// <summary>
        /// HTTP response status, when available.
        /// </summary>
        public int? HttpStatusCode { get; set; }

        /// <summary>
        /// Whether the attempt succeeded.
        /// </summary>
        public bool Success { get; set; }

        /// <summary>
        /// Sanitised failure information.
        /// </summary>
        [MaxLength(4000)]
        public string Error { get; set; }

        /// <summary>
        /// Sanitised failure category, when the attempt failed.
        /// </summary>
        [MaxLength(50)]
        public string FailureCategory { get; set; }
    }
}
