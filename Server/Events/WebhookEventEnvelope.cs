using System;

namespace StudioElf.Module.WebhookHub.Events
{
    /// <summary>
    /// The standard envelope applied to every captured Webhook Hub event.
    /// </summary>
    public sealed class WebhookEventEnvelope
    {
        /// <summary>
        /// The unique event identity.
        /// </summary>
        public Guid EventId { get; init; }

        /// <summary>
        /// The stable registered event type name.
        /// </summary>
        public string EventType { get; init; }

        /// <summary>
        /// The UTC timestamp of the original business event.
        /// </summary>
        public DateTime OccurredUtc { get; init; }

        /// <summary>
        /// The originating Oqtane site.
        /// </summary>
        public int SiteId { get; init; }

        /// <summary>
        /// The originating Oqtane module, where applicable.
        /// </summary>
        public int? ModuleId { get; init; }

        /// <summary>
        /// The payload schema version.
        /// </summary>
        public int SchemaVersion { get; init; }

        /// <summary>
        /// The serialised event payload as JSON.
        /// </summary>
        public string Payload { get; init; }
    }
}
