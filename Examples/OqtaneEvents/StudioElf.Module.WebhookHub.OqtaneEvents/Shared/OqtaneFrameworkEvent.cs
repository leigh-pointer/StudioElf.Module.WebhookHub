using System;

namespace StudioElf.Module.WebhookHub.OqtaneEvents
{
    /// <summary>
    /// Reference-only payload describing an Oqtane framework SyncEvent.
    /// </summary>
    /// <remarks>
    /// Values originate from the framework SyncEvent. No entity data is retrieved or
    /// serialized.
    /// </remarks>
    public sealed class OqtaneFrameworkEvent
    {
        /// <summary>
        /// The originating Oqtane tenant.
        /// </summary>
        public int TenantId { get; set; }

        /// <summary>
        /// The originating Oqtane site.
        /// </summary>
        public int SiteId { get; set; }

        /// <summary>
        /// The framework entity name, for example Page or User.
        /// </summary>
        public string EntityName { get; set; } = string.Empty;

        /// <summary>
        /// The framework entity identifier.
        /// </summary>
        public int EntityId { get; set; }

        /// <summary>
        /// The framework action, for example Create, Update, Delete, Login, Logout or Download.
        /// </summary>
        public string Action { get; set; } = string.Empty;

        /// <summary>
        /// The UTC time the framework event was raised.
        /// </summary>
        public DateTime OccurredUtc { get; set; }
    }
}
