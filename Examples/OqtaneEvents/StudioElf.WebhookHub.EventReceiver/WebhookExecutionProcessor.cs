using System.Text.Json;
using StudioElf.Module.WebhookHubExamples.Receiver;

namespace StudioElf.WebhookHub.EventReceiver
{
    public sealed class WebhookProcessingOutcome
    {
        public int StatusCode { get; init; }

        public string Status { get; init; } = string.Empty;

        public Guid? EventId { get; init; }

        public string? EventType { get; init; }

        public string Message { get; init; } = string.Empty;
    }

    /// <summary>
    /// Verifies, parses, deduplicates and records incoming Oqtane framework events.
    /// </summary>
    public sealed class WebhookExecutionProcessor
    {
        public const string ExpectedEventType = "oqtane.framework.event";
        public const string DiagnosticEventType = "studioelf.webhook.test";

        private readonly string _secret;
        private readonly IWebhookIdempotencyStore _idempotencyStore;
        private readonly WebhookExecutionStore _store;
        private readonly TimeProvider _timeProvider;
        private readonly TimeSpan _timestampTolerance;

        public WebhookExecutionProcessor(
            string secret,
            IWebhookIdempotencyStore idempotencyStore,
            WebhookExecutionStore store,
            TimeProvider timeProvider,
            TimeSpan timestampTolerance)
        {
            if (string.IsNullOrWhiteSpace(secret))
            {
                throw new ArgumentException("A signing secret is required.", nameof(secret));
            }

            _secret = secret;
            _idempotencyStore = idempotencyStore;
            _store = store;
            _timeProvider = timeProvider;
            _timestampTolerance = timestampTolerance;
        }

        public async Task<WebhookProcessingOutcome> ProcessAsync(
            byte[] body,
            IReadOnlyDictionary<string, string> headers,
            CancellationToken cancellationToken = default)
        {
            _store.RecordReceived();

            var receivedUtc = _timeProvider.GetUtcNow();
            var timestamp = GetHeader(headers, WebhookSignatureVerifier.TimestampHeader);
            var signature = GetHeader(headers, WebhookSignatureVerifier.SignatureHeader);

            var verification = WebhookSignatureVerifier.Verify(
                body,
                _secret,
                timestamp,
                signature,
                receivedUtc,
                _timestampTolerance);

            if (!verification.IsValid)
            {
                var statusCode = verification.Status == WebhookVerificationStatus.Malformed ? 400 : 401;
                var verificationText = verification.Status switch
                {
                    WebhookVerificationStatus.Malformed => "Malformed",
                    WebhookVerificationStatus.TimestampOutOfTolerance => "Timestamp out of tolerance",
                    _ => "Invalid signature"
                };

                _store.AddRecord(
                    receivedUtc,
                    null,
                    null,
                    null,
                    null,
                    null,
                    null,
                    null,
                    null,
                    verificationText,
                    "Rejected",
                    statusCode,
                    verification.Message);

                return new WebhookProcessingOutcome
                {
                    StatusCode = statusCode,
                    Status = statusCode == 400 ? "BadRequest" : "Unauthorized",
                    Message = verification.Message
                };
            }

            if (!TryParseEvent(body, out var parsed, out var parseError))
            {
                _store.AddRecord(
                    receivedUtc,
                    parsed.EventId,
                    parsed.EventType,
                    parsed.TenantId,
                    parsed.SiteId,
                    parsed.EntityName,
                    parsed.EntityId,
                    parsed.Action,
                    parsed.OccurredUtc,
                    "Valid",
                    "Rejected",
                    400,
                    parseError);

                return new WebhookProcessingOutcome
                {
                    StatusCode = 400,
                    Status = "BadRequest",
                    EventId = parsed.EventId,
                    EventType = parsed.EventType,
                    Message = parseError
                };
            }

            var eventId = parsed.EventId!.Value;
            var acceptedMessage = string.Equals(parsed.EventType, DiagnosticEventType, StringComparison.Ordinal)
                ? "Diagnostic test event accepted and recorded."
                : "Framework event accepted and recorded.";

            var recorded = await _idempotencyStore.TryRecordAsync(
                eventId.ToString(),
                receivedUtc,
                cancellationToken);

            if (!recorded)
            {
                _store.RecordDuplicate();

                return new WebhookProcessingOutcome
                {
                    StatusCode = 200,
                    Status = "Duplicate",
                    EventId = eventId,
                    EventType = parsed.EventType,
                    Message = "Event already processed."
                };
            }

            _store.AddRecord(
                receivedUtc,
                eventId,
                parsed.EventType,
                parsed.TenantId,
                parsed.SiteId,
                parsed.EntityName,
                parsed.EntityId,
                parsed.Action,
                parsed.OccurredUtc,
                "Valid",
                "Accepted",
                200,
                acceptedMessage);

            return new WebhookProcessingOutcome
            {
                StatusCode = 200,
                Status = "Accepted",
                EventId = eventId,
                EventType = parsed.EventType,
                Message = acceptedMessage
            };
        }

        private static bool TryParseEvent(byte[] body, out ParsedEvent parsed, out string error)
        {
            parsed = new ParsedEvent();
            error = "Invalid event payload.";

            try
            {
                using var document = JsonDocument.Parse(body);
                var root = document.RootElement;

                if (root.ValueKind != JsonValueKind.Object)
                {
                    return false;
                }

                if (root.TryGetProperty("eventId", out var eventIdElement)
                    && eventIdElement.TryGetGuid(out var eventId)
                    && eventId != Guid.Empty)
                {
                    parsed.EventId = eventId;
                }

                if (root.TryGetProperty("eventType", out var eventTypeElement)
                    && eventTypeElement.ValueKind == JsonValueKind.String)
                {
                    parsed.EventType = eventTypeElement.GetString();
                }

                if (!root.TryGetProperty("payload", out var payload) || payload.ValueKind != JsonValueKind.Object)
                {
                    return false;
                }

                if (parsed.EventId == null || string.IsNullOrWhiteSpace(parsed.EventType))
                {
                    return false;
                }

                if (string.Equals(parsed.EventType, DiagnosticEventType, StringComparison.Ordinal))
                {
                    return TryParseDiagnosticEvent(root, payload, parsed);
                }

                if (!string.Equals(parsed.EventType, ExpectedEventType, StringComparison.Ordinal))
                {
                    return false;
                }

                if (!payload.TryGetProperty("tenantId", out var tenantElement) || !tenantElement.TryGetInt32(out var tenantId) || tenantId <= 0)
                {
                    return false;
                }

                if (!payload.TryGetProperty("siteId", out var siteElement) || !siteElement.TryGetInt32(out var siteId) || siteId <= 0)
                {
                    return false;
                }

                if (!payload.TryGetProperty("entityName", out var entityNameElement)
                    || entityNameElement.ValueKind != JsonValueKind.String
                    || string.IsNullOrWhiteSpace(entityNameElement.GetString()))
                {
                    return false;
                }

                if (!payload.TryGetProperty("entityId", out var entityIdElement) || !entityIdElement.TryGetInt32(out var entityId))
                {
                    return false;
                }

                if (!payload.TryGetProperty("action", out var actionElement)
                    || actionElement.ValueKind != JsonValueKind.String
                    || string.IsNullOrWhiteSpace(actionElement.GetString()))
                {
                    return false;
                }

                if (!payload.TryGetProperty("occurredUtc", out var occurredElement) || !occurredElement.TryGetDateTime(out var occurredUtc))
                {
                    return false;
                }

                parsed.TenantId = tenantId;
                parsed.SiteId = siteId;
                parsed.EntityName = entityNameElement.GetString();
                parsed.EntityId = entityId;
                parsed.Action = actionElement.GetString();
                parsed.OccurredUtc = DateTime.SpecifyKind(occurredUtc, DateTimeKind.Utc);
                error = string.Empty;
                return true;
            }
            catch (JsonException)
            {
                return false;
            }
        }

        private static bool TryParseDiagnosticEvent(JsonElement root, JsonElement payload, ParsedEvent parsed)
        {
            if (!payload.TryGetProperty("test", out var testElement) || testElement.ValueKind != JsonValueKind.True)
            {
                return false;
            }

            if (root.TryGetProperty("siteId", out var siteElement)
                && siteElement.TryGetInt32(out var siteId)
                && siteId > 0)
            {
                parsed.SiteId = siteId;
            }

            if (root.TryGetProperty("occurredUtc", out var occurredElement)
                && occurredElement.TryGetDateTime(out var occurredUtc))
            {
                parsed.OccurredUtc = DateTime.SpecifyKind(occurredUtc, DateTimeKind.Utc);
            }

            return true;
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

        private sealed class ParsedEvent
        {
            public Guid? EventId { get; set; }

            public string? EventType { get; set; }

            public int? TenantId { get; set; }

            public int? SiteId { get; set; }

            public string? EntityName { get; set; }

            public int? EntityId { get; set; }

            public string? Action { get; set; }

            public DateTime? OccurredUtc { get; set; }
        }
    }
}
