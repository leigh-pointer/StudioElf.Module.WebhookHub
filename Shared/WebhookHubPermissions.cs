namespace StudioElf.Module.WebhookHub
{
    /// <summary>
    /// Administrative capability permission names for StudioElf Webhook Hub.
    /// </summary>
    public static class WebhookHubPermissions
    {
        public const string ManageEndpoints = "ManageEndpoints";

        public const string ManageSubscriptions = "ManageSubscriptions";

        public const string ViewDiagnostics = "ViewDiagnostics";

        public const string RetryDeliveries = "RetryDeliveries";

        public const string ManageSecurity = "ManageSecurity";

        /// <summary>
        /// Module permission names exposed to Oqtane permission administration.
        /// </summary>
        public const string PermissionNamesList = "View,Edit,ManageEndpoints,ManageSubscriptions,ViewDiagnostics,RetryDeliveries,ManageSecurity";
    }
}
