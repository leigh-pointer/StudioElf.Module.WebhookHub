using StudioElf.WebhookHub.Abstractions;

namespace StudioElf.Module.WebhookHub.OqtaneEvents.Events
{
    /// <summary>
    /// Registration descriptor for native Oqtane framework events.
    /// </summary>
    public static class OqtaneFrameworkEventRegistration
    {
        public static WebhookEventRegistration Create()
        {
            return new WebhookEventRegistration(
                typeof(OqtaneFrameworkEvent),
                OqtaneFrameworkEventTypes.EventType,
                OqtaneFrameworkEventTypes.SchemaVersion,
                displayName: "Oqtane framework event",
                description: "Reference event published when Oqtane raises a supported framework SyncEvent.",
                publisher: OqtaneFrameworkEventTypes.Publisher);
        }
    }
}
