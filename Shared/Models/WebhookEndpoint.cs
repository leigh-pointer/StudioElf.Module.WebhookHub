using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;
using Oqtane.Models;

namespace StudioElf.Module.WebhookHub.Models
{
    /// <summary>
    /// A configured external webhook destination owned by an Oqtane site.
    /// </summary>
    [Table("StudioElfWebhookHubEndpoint")]
    public class WebhookEndpoint : ModelBase
    {
        [Key]
        public int WebhookEndpointId { get; set; }

        /// <summary>
        /// The owning Oqtane site.
        /// </summary>
        public int SiteId { get; set; }

        /// <summary>
        /// Human-readable endpoint name.
        /// </summary>
        [MaxLength(200)]
        public string Name { get; set; }

        /// <summary>
        /// The destination URL.
        /// </summary>
        [MaxLength(2000)]
        public string Url { get; set; }

        /// <summary>
        /// Whether the endpoint accepts new deliveries.
        /// </summary>
        public bool IsEnabled { get; set; }

        /// <summary>
        /// HTTP request timeout in seconds.
        /// </summary>
        public int TimeoutSeconds { get; set; }

        /// <summary>
        /// Data Protection protected endpoint secret. Never serialized to clients.
        /// </summary>
        [JsonIgnore]
        [MaxLength(4000)]
        public string ProtectedSecret { get; set; }

        /// <summary>
        /// Indicates whether an endpoint secret has been generated.
        /// </summary>
        [NotMapped]
        public bool HasSecret => !string.IsNullOrEmpty(ProtectedSecret);
    }
}
