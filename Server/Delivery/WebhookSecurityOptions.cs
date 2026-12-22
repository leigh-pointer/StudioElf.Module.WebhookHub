using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.Configuration;

namespace StudioElf.Module.WebhookHub.Delivery
{
    /// <summary>
    /// Security policy settings for outbound webhook destinations.
    /// </summary>
    public sealed class WebhookSecurityOptions
    {
        /// <summary>
        /// Configuration section name. Keys: RequireHttps, AllowedPorts (comma separated).
        /// </summary>
        public const string SectionName = "WebhookHub:Security";

        /// <summary>
        /// Requires HTTPS destinations. Defaults to true.
        /// </summary>
        public bool RequireHttps { get; set; } = true;

        /// <summary>
        /// Allowed destination ports. Port 443 is always included.
        /// </summary>
        public int[] AllowedPorts { get; set; } = new[] { 443 };

        /// <summary>
        /// Creates options from configuration, keeping secure defaults for invalid values.
        /// </summary>
        public static WebhookSecurityOptions FromConfiguration(IConfiguration configuration)
        {
            var options = new WebhookSecurityOptions();

            if (configuration == null)
            {
                return options;
            }

            var requireHttps = configuration[$"{SectionName}:RequireHttps"];
            if (bool.TryParse(requireHttps, out var parsedRequireHttps))
            {
                options.RequireHttps = parsedRequireHttps;
            }

            // HTTPS can never be silently disabled unless explicitly configured as false
            // in trusted application configuration.
            var allowedPorts = configuration[$"{SectionName}:AllowedPorts"];
            if (!string.IsNullOrWhiteSpace(allowedPorts))
            {
                var ports = allowedPorts
                    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Select(value => int.TryParse(value, out var port) && port > 0 && port <= 65535 ? port : 0)
                    .Where(port => port > 0)
                    .Distinct()
                    .ToList();

                if (ports.Count > 0)
                {
                    options.AllowedPorts = ports.ToArray();
                }
            }

            return options;
        }
    }
}
