namespace StudioElf.Module.WebhookHub.Delivery
{
    /// <summary>
    /// Reserved diagnostic test event details for administrative endpoint testing.
    /// </summary>
    public static class WebhookDiagnosticTest
    {
        /// <summary>
        /// Reserved event type used only for endpoint test requests. It is not a business
        /// event and is not registered with the event registry.
        /// </summary>
        public const string EventType = "studioelf.webhook.test";

        /// <summary>
        /// Diagnostic payload used for endpoint test requests.
        /// </summary>
        public const string PayloadJson = "{\"test\":true,\"message\":\"Diagnostic test request from StudioElf Webhook Hub.\"}";
    }
}
