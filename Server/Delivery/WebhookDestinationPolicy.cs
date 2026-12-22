using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;

namespace StudioElf.Module.WebhookHub.Delivery
{
    /// <summary>
    /// Explicit outbound destination policy: scheme, credentials, port, host and
    /// prohibited IP literal checks. DNS and resolved-address checks are layered on
    /// top by <see cref="WebhookDestinationValidator"/>.
    /// </summary>
    public sealed class WebhookDestinationPolicy
    {
        public WebhookDestinationPolicy(IEnumerable<int> allowedPorts = null, bool requireHttps = true)
        {
            RequireHttps = requireHttps;

            var ports = allowedPorts?
                .Where(port => port > 0 && port <= 65535)
                .Distinct()
                .ToList() ?? new List<int>();

            if (!ports.Contains(443))
            {
                ports.Add(443);
            }

            AllowedPorts = ports.ToHashSet();
        }

        public bool RequireHttps { get; }

        public IReadOnlySet<int> AllowedPorts { get; }

        public void ValidateUri(Uri destination, Func<IPAddress, bool> isProhibited)
        {
            ArgumentNullException.ThrowIfNull(destination);
            ArgumentNullException.ThrowIfNull(isProhibited);

            if (!destination.IsAbsoluteUri)
            {
                throw new WebhookDestinationException("Destination must be an absolute URI.");
            }

            var isHttps = string.Equals(destination.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase);
            var isHttp = string.Equals(destination.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase);

            if (RequireHttps && !isHttps)
            {
                throw new WebhookDestinationException("Destination must use HTTPS.");
            }

            if (!isHttps && !(isHttp && !RequireHttps))
            {
                throw new WebhookDestinationException("Destination scheme is not supported.");
            }

            if (!string.IsNullOrEmpty(destination.UserInfo))
            {
                throw new WebhookDestinationException("Destination must not include credentials.");
            }

            if (!AllowedPorts.Contains(destination.Port))
            {
                throw new WebhookDestinationException("Destination port is not allowed by security policy.");
            }

            var host = destination.DnsSafeHost;
            if (string.IsNullOrWhiteSpace(host))
            {
                throw new WebhookDestinationException("Destination host is missing.");
            }

            var normalizedHost = host.TrimEnd('.');
            if (string.Equals(normalizedHost, "localhost", StringComparison.OrdinalIgnoreCase)
                || normalizedHost.EndsWith(".localhost", StringComparison.OrdinalIgnoreCase))
            {
                throw new WebhookDestinationException("Destination host is prohibited.");
            }

            if (IPAddress.TryParse(normalizedHost, out var literal) && isProhibited(literal))
            {
                throw new WebhookDestinationException("Destination resolves to a prohibited address.");
            }
        }
    }
}
