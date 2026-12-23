using Microsoft.Extensions.Configuration;

namespace StudioElf.Module.WebhookHub.Administration
{
    /// <summary>
    /// Administrative display settings for Webhook Hub.
    /// </summary>
    public sealed class WebhookAdministrationOptions
    {
        /// <summary>
        /// Configuration section name. Keys: ShowEventPayloads.
        /// </summary>
        public const string SectionName = "WebhookHub:Administration";

        /// <summary>
        /// When true, delivered event payload JSON is returned to administrators who also
        /// have the ViewDiagnostics capability. Defaults to false because arbitrary
        /// module payloads may contain sensitive data. Intended for development and
        /// diagnostic environments only; never enable it as a substitute for access control.
        /// </summary>
        public bool ShowEventPayloads { get; set; }

        public static WebhookAdministrationOptions FromConfiguration(IConfiguration configuration)
        {
            var options = new WebhookAdministrationOptions();

            if (configuration == null)
            {
                return options;
            }

            var showEventPayloads = configuration[$"{SectionName}:ShowEventPayloads"];
            if (bool.TryParse(showEventPayloads, out var parsedShowEventPayloads))
            {
                options.ShowEventPayloads = parsedShowEventPayloads;
            }

            return options;
        }
    }
}
