using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace StudioElf.Module.WebhookHub.Delivery
{
    /// <summary>
    /// HMAC-SHA256 request signing contract for outbound webhook deliveries.
    /// </summary>
    /// <remarks>
    /// Signed message: UTF-8 timestamp in Unix seconds, a period, then the exact
    /// transmitted request body bytes. Header representation: sha256=hex.
    /// </remarks>
    public static class WebhookSignature
    {
        public const string EventIdHeader = "X-Webhook-Id";

        public const string LegacyEventIdHeader = "X-Webhook-Event-Id";

        public const string TimestampHeader = "X-Webhook-Timestamp";

        public const string SignatureHeader = "X-Webhook-Signature";

        public const string SignaturePrefix = "sha256=";

        /// <summary>
        /// Default recommended timestamp tolerance for receivers.
        /// </summary>
        public static readonly TimeSpan DefaultTimestampTolerance = TimeSpan.FromMinutes(5);

        /// <summary>
        /// Computes the raw HMAC-SHA256 signature over the exact body bytes.
        /// </summary>
        public static byte[] ComputeSignature(byte[] body, string secret, long timestampUnixSeconds)
        {
            ArgumentNullException.ThrowIfNull(body);

            if (string.IsNullOrEmpty(secret))
            {
                throw new ArgumentException("A signing secret is required.", nameof(secret));
            }

            var prefix = Encoding.UTF8.GetBytes(
                timestampUnixSeconds.ToString(CultureInfo.InvariantCulture) + ".");

            var message = new byte[prefix.Length + body.Length];
            Buffer.BlockCopy(prefix, 0, message, 0, prefix.Length);
            Buffer.BlockCopy(body, 0, message, prefix.Length, body.Length);

            var key = Encoding.UTF8.GetBytes(secret);
            return HMACSHA256.HashData(key, message);
        }

        /// <summary>
        /// Formats the signature header value as sha256=hexadecimal.
        /// </summary>
        public static string FormatSignature(byte[] signature)
        {
            ArgumentNullException.ThrowIfNull(signature);
            return SignaturePrefix + Convert.ToHexString(signature).ToLowerInvariant();
        }

        /// <summary>
        /// Computes and formats the signature header value.
        /// </summary>
        public static string CreateSignatureHeader(byte[] body, string secret, long timestampUnixSeconds)
        {
            return FormatSignature(ComputeSignature(body, secret, timestampUnixSeconds));
        }
    }
}
