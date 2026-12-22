using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace StudioElf.Module.WebhookHub.Delivery
{
    /// <summary>
    /// Default destination validator. Rejects non-HTTPS schemes and non-public addresses,
    /// including private, loopback, link-local, multicast, reserved and documentation ranges.
    /// </summary>
    public sealed class WebhookDestinationValidator : IWebhookDestinationValidator
    {
        private readonly Func<string, CancellationToken, Task<IPAddress[]>> _resolver;

        /// <summary>
        /// Initialises a validator using the supplied resolver or system DNS.
        /// </summary>
        public WebhookDestinationValidator(Func<string, CancellationToken, Task<IPAddress[]>> resolver = null)
        {
            _resolver = resolver ?? ((host, cancellationToken) => Dns.GetHostAddressesAsync(host, cancellationToken));
        }

        public async Task ValidateAsync(Uri destination, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(destination);

            if (!destination.IsAbsoluteUri)
            {
                throw new WebhookDestinationException("Destination must be an absolute URI.");
            }

            if (!string.Equals(destination.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
            {
                throw new WebhookDestinationException("Destination must use HTTPS.");
            }

            if (!string.IsNullOrEmpty(destination.UserInfo))
            {
                throw new WebhookDestinationException("Destination must not include credentials.");
            }

            var host = destination.DnsSafeHost;
            if (string.IsNullOrWhiteSpace(host))
            {
                throw new WebhookDestinationException("Destination host is missing.");
            }

            if (string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase)
                || host.EndsWith(".localhost", StringComparison.OrdinalIgnoreCase))
            {
                throw new WebhookDestinationException("Destination host is prohibited.");
            }

            await ResolveAndValidateAsync(host, cancellationToken);
        }

        public async Task<IReadOnlyList<IPAddress>> ResolveAndValidateAsync(string host, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(host))
            {
                throw new WebhookDestinationException("Destination host is missing.");
            }

            IPAddress[] addresses;

            if (IPAddress.TryParse(host, out var literal))
            {
                addresses = new[] { literal };
            }
            else
            {
                try
                {
                    addresses = await _resolver(host, cancellationToken);
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception exception)
                {
                    throw new WebhookDestinationException("Destination host could not be resolved.", exception);
                }
            }

            if (addresses == null || addresses.Length == 0)
            {
                throw new WebhookDestinationException("Destination host did not resolve to an address.");
            }

            foreach (var address in addresses)
            {
                if (IsProhibited(address))
                {
                    throw new WebhookDestinationException("Destination resolves to a prohibited address.");
                }
            }

            return addresses;
        }

        public bool IsProhibited(IPAddress address)
        {
            if (address == null)
            {
                return true;
            }

            if (address.AddressFamily == AddressFamily.InterNetworkV6)
            {
                if (address.IsIPv4MappedToIPv6)
                {
                    return IsProhibited(address.MapToIPv4());
                }

                if (address.Equals(IPAddress.IPv6Any)
                    || address.Equals(IPAddress.IPv6Loopback)
                    || address.Equals(IPAddress.IPv6None)
                    || address.IsIPv6LinkLocal
                    || address.IsIPv6SiteLocal
                    || address.IsIPv6Multicast
                    || (address.GetAddressBytes()[0] & 0xFE) == 0xFC)
                {
                    return true;
                }

                var bytes = address.GetAddressBytes();
                // 2001:db8::/32 documentation range
                if (bytes[0] == 0x20 && bytes[1] == 0x01 && bytes[2] == 0x0D && bytes[3] == 0xB8)
                {
                    return true;
                }

                // 64:ff9b::/96 NAT64 range
                if (bytes[0] == 0x00 && bytes[1] == 0x64 && bytes[2] == 0xFF && bytes[3] == 0x9B)
                {
                    return true;
                }

                // fec0::/10 deprecated site-local range
                if (bytes[0] == 0xFE && (bytes[1] & 0xC0) == 0xC0)
                {
                    return true;
                }

                return false;
            }

            if (address.AddressFamily != AddressFamily.InterNetwork)
            {
                return true;
            }

            var octets = address.GetAddressBytes();
            var first = octets[0];
            var second = octets[1];

            if (first == 0 || first == 10 || first == 127 || first >= 224)
            {
                return true;
            }

            if (first == 100 && second >= 64 && second <= 127)
            {
                return true;
            }

            if (first == 169 && second == 254)
            {
                return true;
            }

            if (first == 172 && second >= 16 && second <= 31)
            {
                return true;
            }

            if (first == 192 && second == 168)
            {
                return true;
            }

            if (first == 192 && second == 0 && (octets[2] == 0 || octets[2] == 2))
            {
                return true;
            }

            if (first == 198 && (second == 18 || second == 19))
            {
                return true;
            }

            if (first == 198 && second == 51 && octets[2] == 100)
            {
                return true;
            }

            if (first == 203 && second == 0 && octets[2] == 113)
            {
                return true;
            }

            return false;
        }
    }
}
