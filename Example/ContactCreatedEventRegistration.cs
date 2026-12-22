using StudioElf.WebhookHub.Abstractions;

namespace StudioElf.Module.WebhookHubExample
{
    /// <summary>
    /// Registration metadata for <see cref="ContactCreatedEvent"/>.
    /// </summary>
    /// <remarks>
    /// An Oqtane server startup registers this descriptor with the application service
    /// collection. The descriptor references only the abstractions assembly.
    /// </remarks>
    public static class ContactCreatedEventRegistration
    {
        /// <summary>
        /// The stable event type identifier.
        /// </summary>
        public const string EventType = "contact.created";

        /// <summary>
        /// The current payload schema version.
        /// </summary>
        public const int SchemaVersion = 1;

        /// <summary>
        /// Creates a registration descriptor for <see cref="ContactCreatedEvent"/>.
        /// </summary>
        public static WebhookEventRegistration Create()
        {
            return new WebhookEventRegistration(
                typeof(ContactCreatedEvent),
                EventType,
                SchemaVersion,
                displayName: "Contact created",
                description: "Published after a CRM contact is created.",
                publisher: "StudioElf.Module.WebhookHubExample");
        }
    }
}
