using System;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace StudioElf.Module.WebhookHub.Delivery
{
    /// <summary>
    /// Named HTTP client and connection handler for outbound webhook delivery.
    /// </summary>
    public static class WebhookHttpClient
    {
        /// <summary>
        /// Named client used by the delivery transport.
        /// </summary>
        public const string Name = "WebhookHubDelivery";

        /// <summary>
        /// Creates a primary handler with redirects disabled and connect-time destination validation.
        /// </summary>
        /// <remarks>
        /// Validating in the connect callback closes the DNS rebinding gap: the address that
        /// is validated is the address the socket connects to.
        /// </remarks>
        public static SocketsHttpHandler CreateHandler(IWebhookDestinationValidator validator)
        {
            ArgumentNullException.ThrowIfNull(validator);

            return new SocketsHttpHandler
            {
                AllowAutoRedirect = false,
                UseCookies = false,
                UseProxy = false,
                AutomaticDecompression = DecompressionMethods.None,
                PooledConnectionLifetime = TimeSpan.FromMinutes(5),
                ConnectCallback = async (context, cancellationToken) =>
                {
                    var addresses = await validator.ResolveAndValidateAsync(
                        context.DnsEndPoint.Host,
                        cancellationToken);

                    Exception lastError = null;

                    foreach (var address in addresses)
                    {
                        var socket = new Socket(address.AddressFamily, SocketType.Stream, ProtocolType.Tcp)
                        {
                            NoDelay = true
                        };

                        try
                        {
                            await socket.ConnectAsync(
                                new IPEndPoint(address, context.DnsEndPoint.Port),
                                cancellationToken);
                            return new NetworkStream(socket, ownsSocket: true);
                        }
                        catch (OperationCanceledException)
                        {
                            socket.Dispose();
                            throw;
                        }
                        catch (Exception exception)
                        {
                            socket.Dispose();
                            lastError = exception;
                        }
                    }

                    throw lastError ?? new WebhookDestinationException("Destination could not be connected.");
                }
            };
        }
    }
}
