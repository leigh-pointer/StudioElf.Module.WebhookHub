using System;

namespace StudioElf.WebhookHub.Abstractions
{
    /// <summary>
    /// Describes a business event type understood by StudioElf Webhook Hub.
    /// </summary>
    /// <remarks>
    /// A publishing module registers an event type by adding a registration to the
    /// application service collection during its Oqtane server startup. The Hub's
    /// event registry consumes all registered descriptors.
    /// Optional descriptive metadata is informational only and is not used for
    /// authorization.
    /// </remarks>
    public sealed class WebhookEventRegistration
    {
        /// <summary>
        /// Initialises a new registration descriptor.
        /// </summary>
        /// <param name="eventClrType">The event payload CLR type.</param>
        /// <param name="eventType">The stable, vendor-neutral event type name.</param>
        /// <param name="schemaVersion">The payload schema version. Must be greater than zero.</param>
        /// <param name="displayName">Optional human-readable event name.</param>
        /// <param name="description">Optional description of when the event is published.</param>
        /// <param name="publisher">Optional publishing module or component identifier.</param>
        public WebhookEventRegistration(
            Type eventClrType,
            string eventType,
            int schemaVersion = 1,
            string displayName = null,
            string description = null,
            string publisher = null)
        {
            ArgumentNullException.ThrowIfNull(eventClrType);

            if (string.IsNullOrWhiteSpace(eventType))
            {
                throw new ArgumentException("An event type name is required.", nameof(eventType));
            }

            if (schemaVersion <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(schemaVersion), "The schema version must be greater than zero.");
            }

            EventClrType = eventClrType;
            EventType = eventType;
            SchemaVersion = schemaVersion;
            DisplayName = NormalizeOptional(displayName);
            Description = NormalizeOptional(description);
            Publisher = NormalizeOptional(publisher);
        }

        /// <summary>
        /// The event payload CLR type.
        /// </summary>
        public Type EventClrType { get; }

        /// <summary>
        /// The stable event type name published to external systems.
        /// </summary>
        public string EventType { get; }

        /// <summary>
        /// The payload schema version.
        /// </summary>
        public int SchemaVersion { get; }

        /// <summary>
        /// Optional human-readable event name for discovery and administration.
        /// </summary>
        public string DisplayName { get; }

        /// <summary>
        /// Optional description of when the event is published.
        /// </summary>
        public string Description { get; }

        /// <summary>
        /// Optional publishing module or component identifier.
        /// </summary>
        public string Publisher { get; }

        private static string NormalizeOptional(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }
    }
}
