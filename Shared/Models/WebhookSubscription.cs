using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Oqtane.Models;

namespace StudioElf.Module.WebhookHub.Models
{
    /// <summary>
    /// Associates a registered event type with an endpoint within a site.
    /// </summary>
    [Table("StudioElfWebhookHubSubscription")]
    public class WebhookSubscription : ModelBase
    {
        [Key]
        public int WebhookSubscriptionId { get; set; }

        /// <summary>
        /// The owning Oqtane site.
        /// </summary>
        public int SiteId { get; set; }

        /// <summary>
        /// The associated endpoint.
        /// </summary>
        public int WebhookEndpointId { get; set; }

        /// <summary>
        /// The registered event type name.
        /// </summary>
        [MaxLength(200)]
        public string EventType { get; set; }

        /// <summary>
        /// Whether the subscription is active.
        /// </summary>
        public bool IsEnabled { get; set; }
    }
}
