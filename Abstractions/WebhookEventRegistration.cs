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
    /// </remarks>
    public sealed class WebhookEventRegistration
    {
        /// <summary>
        /// Initialises a new registration descriptor.
        /// </summary>
        /// <param name="eventClrType">The event payload CLR type.</param>
        /// <param name="eventType">The stable, vendor-neutral event type name.</param>
        /// <param name="schemaVersion">The payload schema version. Must be greater than zero.</param>
        public WebhookEventRegistration(Type eventClrType, string eventType, int schemaVersion = 1)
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
    }
}
