namespace StudioElf.Module.WebhookHub.Models
{
    /// <summary>
    /// Event type metadata presented to administrators during subscription configuration.
    /// </summary>
    public sealed class WebhookEventTypeInfo
    {
        public string EventType { get; set; }

        public int SchemaVersion { get; set; }

        public string DisplayName { get; set; }

        public string Description { get; set; }

        public string Publisher { get; set; }
    }
}
