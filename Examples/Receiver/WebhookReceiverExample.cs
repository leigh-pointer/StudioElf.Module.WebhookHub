using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace StudioElf.Module.WebhookHubExamples.Receiver
{
    public enum WebhookReceiveStatus
    {
        Accepted,
        Duplicate,
        BadRequest,
        Unauthorized
    }

    public sealed class WebhookReceiveResult
    {
        public WebhookReceiveStatus Status { get; init; }

        public Guid? EventId { get; init; }

        public string? EventType { get; init; }

        public string Message { get; init; } = string.Empty;
    }

    /// <summary>
    /// Example receiving handler demonstrating signature verification, event parsing,
    /// timestamp tolerance and EventId idempotency.
    /// </summary>
    public sealed class WebhookReceiverExample
    {
        private readonly string _secret;
        private readonly IWebhookIdempotencyStore _idempotencyStore;
        private readonly TimeProvider _timeProvider;
        private readonly TimeSpan _timestampTolerance;

        public WebhookReceiverExample(
            string secret,
            IWebhookIdempotencyStore idempotencyStore,
            TimeProvider? timeProvider = null,
            TimeSpan? timestampTolerance = null)
        {
            if (string.IsNullOrWhiteSpace(secret))
            {
                throw new ArgumentException("A signing secret is required.", nameof(secret));
            }

            ArgumentNullException.ThrowIfNull(idempotencyStore);
            _secret = secret;
            _idempotencyStore = idempotencyStore;
            _timeProvider = timeProvider ?? TimeProvider.System;
            _timestampTolerance = timestampTolerance ?? WebhookSignatureVerifier.DefaultTimestampTolerance;
        }

        /// <summary>
        /// Processes a raw webhook request. Duplicate EventId values are acknowledged as
        /// Duplicate so the sender stops retrying.
        /// </summary>
        public async Task<WebhookReceiveResult> ReceiveAsync(
            byte[] body,
            IReadOnlyDictionary<string, string> headers,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(body);
            ArgumentNullException.ThrowIfNull(headers);

            cancellationToken.ThrowIfCancellationRequested();

            var timestamp = GetHeader(headers, WebhookSignatureVerifier.TimestampHeader);
            var signature = GetHeader(headers, WebhookSignatureVerifier.SignatureHeader);
            var now = _timeProvider.GetUtcNow();

            var verification = WebhookSignatureVerifier.Verify(
                body,
                _secret,
                timestamp,
                signature,
                now,
                _timestampTolerance);

            if (!verification.IsValid)
            {
                var status = verification.Status == WebhookVerificationStatus.Malformed
                    ? WebhookReceiveStatus.BadRequest
                    : WebhookReceiveStatus.Unauthorized;

                return new WebhookReceiveResult
                {
                    Status = status,
                    Message = verification.Message
                };
            }

            Guid eventId;
            string? eventType;

            try
            {
                using var document = JsonDocument.Parse(body);
                if (!document.RootElement.TryGetProperty("eventId", out var eventIdElement)
                    || !eventIdElement.TryGetGuid(out eventId)
                    || eventId == Guid.Empty)
                {
                    return new WebhookReceiveResult
                    {
                        Status = WebhookReceiveStatus.BadRequest,
                        Message = "Event identity is missing or invalid."
                    };
                }

                eventType = document.RootElement.TryGetProperty("eventType", out var eventTypeElement)
                    ? eventTypeElement.GetString()
                    : null;
            }
            catch (JsonException)
            {
                return new WebhookReceiveResult
                {
                    Status = WebhookReceiveStatus.BadRequest,
                    Message = "Request body is not valid JSON."
                };
            }

            var recorded = await _idempotencyStore.TryRecordAsync(eventId.ToString(), now, cancellationToken);
            if (!recorded)
            {
                return new WebhookReceiveResult
                {
                    Status = WebhookReceiveStatus.Duplicate,
                    EventId = eventId,
                    EventType = eventType,
                    Message = "Event already processed."
                };
            }

            // Process the event here.
            return new WebhookReceiveResult
            {
                Status = WebhookReceiveStatus.Accepted,
                EventId = eventId,
                EventType = eventType,
                Message = "Event accepted."
            };
        }

        private static string? GetHeader(IReadOnlyDictionary<string, string> headers, string name)
        {
            foreach (var header in headers)
            {
                if (string.Equals(header.Key, name, StringComparison.OrdinalIgnoreCase))
                {
                    return header.Value;
                }
            }

            return null;
        }
    }
}
