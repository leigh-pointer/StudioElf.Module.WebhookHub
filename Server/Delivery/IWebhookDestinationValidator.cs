using System;
using System.Collections.Generic;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

namespace StudioElf.Module.WebhookHub.Delivery
{
    /// <summary>
    /// Validates outbound webhook destinations to prevent SSRF and unsafe egress.
    /// </summary>
    public interface IWebhookDestinationValidator
    {
        /// <summary>
        /// Validates destination syntax and policy without DNS resolution: absolute URI,
        /// HTTPS enforcement, credentials, allowed ports, localhost and IP literals.
        /// </summary>
        void ValidatePolicy(string destinationUrl);

        /// <summary>
        /// Validates a destination URI: policy plus resolution of every address.
        /// </summary>
        Task ValidateAsync(Uri destination, CancellationToken cancellationToken = default);

        /// <summary>
        /// Resolves a host and returns its validated public IP addresses.
        /// </summary>
        Task<IReadOnlyList<IPAddress>> ResolveAndValidateAsync(string host, CancellationToken cancellationToken = default);

        /// <summary>
        /// Returns true when the address is a prohibited destination.
        /// </summary>
        bool IsProhibited(IPAddress address);
    }
}
