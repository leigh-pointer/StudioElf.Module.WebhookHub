namespace StudioElf.Module.WebhookHub.Delivery
{
    /// <summary>
    /// Sanitised failure categories recorded in delivery and attempt diagnostics.
    /// </summary>
    public static class WebhookFailureCategories
    {
        public const string Security = "Security";

        public const string Configuration = "Configuration";

        public const string Timeout = "Timeout";

        public const string Network = "Network";

        public const string HttpStatus = "HttpStatus";

        public const string Unexpected = "Unexpected";
    }
}
