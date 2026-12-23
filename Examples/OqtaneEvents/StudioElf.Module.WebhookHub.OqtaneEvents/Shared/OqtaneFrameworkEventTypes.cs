namespace StudioElf.Module.WebhookHub.OqtaneEvents
{
    /// <summary>
    /// Contract constants for the native Oqtane framework event example.
    /// </summary>
    public static class OqtaneFrameworkEventTypes
    {
        /// <summary>
        /// Stable event type registered with Webhook Hub.
        /// </summary>
        public const string EventType = "oqtane.framework.event";

        /// <summary>
        /// Payload schema version.
        /// </summary>
        public const int SchemaVersion = 1;

        /// <summary>
        /// Publisher identifier used in registration metadata.
        /// </summary>
        public const string Publisher = "StudioElf.Module.WebhookHub.OqtaneEvents";

        public const string Create = "Create";

        public const string Update = "Update";

        public const string Delete = "Delete";

        public const string Login = "Login";

        public const string Logout = "Logout";

        public const string Download = "Download";
    }
}
