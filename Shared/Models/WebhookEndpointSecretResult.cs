namespace StudioElf.Module.WebhookHub.Models
{
    /// <summary>
    /// One-time presentation of a newly generated endpoint secret.
    /// </summary>
    public sealed class WebhookEndpointSecretResult
    {
        public int WebhookEndpointId { get; set; }

        /// <summary>
        /// The plaintext secret. Presented once and never retrievable again.
        /// </summary>
        public string Secret { get; set; }
    }
}
