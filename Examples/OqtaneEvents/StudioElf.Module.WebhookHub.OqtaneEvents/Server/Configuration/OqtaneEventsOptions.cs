using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.Configuration;

namespace StudioElf.Module.WebhookHub.OqtaneEvents.Configuration
{
    /// <summary>
    /// Process-wide capture filter for the native Oqtane framework event subscriber.
    /// Configuration is read from the Oqtane server configuration section
    /// <c>WebhookHub:OqtaneEvents</c>.
    /// </summary>
    /// <remarks>
    /// Defaults preserve capture of all supported actions and entities. Filters apply
    /// before Hub publishing, so excluded events do not incur synchronous Hub capture
    /// work or event store growth. All application instances must share the same
    /// configuration because the subscriber is process-wide across tenants and sites.
    /// </remarks>
    public sealed class OqtaneEventsOptions
    {
        public const string SectionName = "WebhookHub:OqtaneEvents";

        public static readonly string[] DefaultActions =
        {
            OqtaneFrameworkEventTypes.Create,
            OqtaneFrameworkEventTypes.Update,
            OqtaneFrameworkEventTypes.Delete,
            OqtaneFrameworkEventTypes.Login,
            OqtaneFrameworkEventTypes.Logout,
            OqtaneFrameworkEventTypes.Download
        };

        /// <summary>
        /// Master switch for framework event capture. Defaults to true.
        /// </summary>
        public bool Enabled { get; set; } = true;

        /// <summary>
        /// Allowed SyncEvent actions. When omitted or empty, all supported actions are
        /// captured. Matching is case-insensitive.
        /// </summary>
        public IReadOnlyList<string> Actions { get; set; } = DefaultActions;

        /// <summary>
        /// Allowed entity names. When omitted or empty, all entity names are captured.
        /// Matching is case-insensitive. Supports framework entity names and synthetic
        /// setting entity names such as SiteSetting, PageSetting and UserSetting.
        /// </summary>
        public IReadOnlyList<string> Entities { get; set; } = Array.Empty<string>();

        public bool Allows(string entityName, string action)
        {
            return Enabled
                && !string.IsNullOrWhiteSpace(action)
                && !string.IsNullOrWhiteSpace(entityName)
                && Contains(Actions, action)
                && (Entities.Count == 0 || Contains(Entities, entityName));
        }

        public static OqtaneEventsOptions FromConfiguration(IConfiguration configuration)
        {
            var options = new OqtaneEventsOptions();

            if (configuration == null)
            {
                return options;
            }

            var enabled = configuration[$"{SectionName}:Enabled"];
            if (bool.TryParse(enabled, out var parsedEnabled))
            {
                options.Enabled = parsedEnabled;
            }

            var actions = ReadList(configuration, "Actions");
            if (actions.Count > 0)
            {
                options.Actions = actions;
            }

            var entities = ReadList(configuration, "Entities");
            if (entities.Count > 0)
            {
                options.Entities = entities;
            }

            return options;
        }

        private static bool Contains(IReadOnlyList<string> values, string value)
        {
            for (var index = 0; index < values.Count; index++)
            {
                if (string.Equals(values[index], value, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private static List<string> ReadList(IConfiguration configuration, string key)
        {
            var section = configuration.GetSection($"{SectionName}:{key}");
            var values = new List<string>();

            // JSON arrays and indexed environment variables appear as child sections.
            foreach (var child in section.GetChildren())
            {
                AddValues(values, child.Value);
            }

            // Single comma or semicolon separated values are also supported, which is
            // convenient for environment variables.
            if (values.Count == 0)
            {
                AddValues(values, section.Value);
            }

            return values
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private static void AddValues(List<string> values, string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                return;
            }

            foreach (var value in raw.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (!string.IsNullOrWhiteSpace(value))
                {
                    values.Add(value);
                }
            }
        }
    }
}
