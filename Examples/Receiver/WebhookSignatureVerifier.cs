using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace StudioElf.Module.WebhookHubExamples.Receiver
{
    public enum WebhookVerificationStatus
    {
        Valid,
        Malformed,
        TimestampOutOfTolerance,
        InvalidSignature
    }

    public sealed class WebhookSignatureVerificationResult
    {
        public WebhookVerificationStatus Status { get; init; }

        public bool IsValid => Status == WebhookVerificationStatus.Valid;

        public string Message { get; init; } = string.Empty;

        public DateTimeOffset? SignedAtUtc { get; init; }
    }

    /// <summary>
    /// Verifies StudioElf Webhook Hub HMAC-SHA256 signatures against exact request bytes.
    /// </summary>
    /// <remarks>
    /// This example is a receiving helper. It is not a Hub runtime dependency.
    /// Signed message: UTF-8 timestamp, a period, then the exact body bytes.
    /// </remarks>
    public static class WebhookSignatureVerifier
    {
        public const string EventIdHeader = "X-Webhook-Id";

        public const string TimestampHeader = "X-Webhook-Timestamp";

        public const string SignatureHeader = "X-Webhook-Signature";

        public const string SignaturePrefix = "sha256=";

        public static readonly TimeSpan DefaultTimestampTolerance = TimeSpan.FromMinutes(5);

        public static WebhookSignatureVerificationResult Verify(
            byte[] body,
            string secret,
            string? timestampHeader,
            string? signatureHeader,
            DateTimeOffset utcNow,
            TimeSpan? tolerance = null)
        {
            if (body == null
                || string.IsNullOrEmpty(secret)
                || !long.TryParse(timestampHeader, NumberStyles.None, CultureInfo.InvariantCulture, out var timestamp)
                || string.IsNullOrEmpty(signatureHeader)
                || !signatureHeader.StartsWith(SignaturePrefix, StringComparison.Ordinal))
            {
                return new WebhookSignatureVerificationResult
                {
                    Status = WebhookVerificationStatus.Malformed,
                    Message = "Missing or malformed signature headers."
                };
            }

            var signedAt = DateTimeOffset.FromUnixTimeSeconds(timestamp);
            var allowedTolerance = tolerance ?? DefaultTimestampTolerance;

            if ((utcNow - signedAt).Duration() > allowedTolerance)
            {
                return new WebhookSignatureVerificationResult
                {
                    Status = WebhookVerificationStatus.TimestampOutOfTolerance,
                    Message = "Request timestamp is outside the allowed tolerance.",
                    SignedAtUtc = signedAt
                };
            }

            byte[] provided;
            try
            {
                provided = Convert.FromHexString(signatureHeader.Substring(SignaturePrefix.Length));
            }
            catch (FormatException)
            {
                return new WebhookSignatureVerificationResult
                {
                    Status = WebhookVerificationStatus.Malformed,
                    Message = "Signature is not valid hexadecimal."
                };
            }

            var prefix = Encoding.UTF8.GetBytes(timestamp.ToString(CultureInfo.InvariantCulture) + ".");
            var message = new byte[prefix.Length + body.Length];
            Buffer.BlockCopy(prefix, 0, message, 0, prefix.Length);
            Buffer.BlockCopy(body, 0, message, prefix.Length, body.Length);

            var expected = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), message);

            if (!CryptographicOperations.FixedTimeEquals(provided, expected))
            {
                return new WebhookSignatureVerificationResult
                {
                    Status = WebhookVerificationStatus.InvalidSignature,
                    Message = "Signature verification failed.",
                    SignedAtUtc = signedAt
                };
            }

            return new WebhookSignatureVerificationResult
            {
                Status = WebhookVerificationStatus.Valid,
                Message = "Signature verified.",
                SignedAtUtc = signedAt
            };
        }
    }
}
