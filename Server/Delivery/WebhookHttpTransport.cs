using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using StudioElf.Module.WebhookHub.Models;

namespace StudioElf.Module.WebhookHub.Delivery
{
    /// <summary>
    /// HTTP POST transport for persisted webhook events with HMAC-SHA256 signing.
    /// </summary>
    public sealed class WebhookHttpTransport : IWebhookHttpTransport
    {
        /// <summary>
        /// Legacy header carrying the original event identity (retained for compatibility).
        /// </summary>
        public const string EventIdHeader = WebhookSignature.LegacyEventIdHeader;

        private static readonly JsonSerializerOptions _serializerOptions = new(JsonSerializerDefaults.Web);

        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IWebhookDestinationValidator _destinationValidator;
        private readonly TimeProvider _timeProvider;

        public WebhookHttpTransport(
            IHttpClientFactory httpClientFactory,
            IWebhookDestinationValidator destinationValidator,
            TimeProvider timeProvider = null)
        {
            _httpClientFactory = httpClientFactory;
            _destinationValidator = destinationValidator;
            _timeProvider = timeProvider ?? TimeProvider.System;
        }

        public async Task<WebhookHttpResult> SendAsync(
            WebhookEvent webhookEvent,
            WebhookDelivery delivery,
            int timeoutSeconds,
            string signingSecret,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(webhookEvent);
            ArgumentNullException.ThrowIfNull(delivery);

            if (string.IsNullOrEmpty(signingSecret))
            {
                return WebhookHttpResult.Failure(
                    null,
                    "Endpoint secret is not configured.",
                    WebhookFailureCategories.Configuration,
                    isPermanentFailure: true);
            }

            if (!Uri.TryCreate(delivery.DestinationUrl, UriKind.Absolute, out var destination))
            {
                return WebhookHttpResult.Failure(
                    null,
                    "Destination URL is invalid.",
                    WebhookFailureCategories.Security,
                    isPermanentFailure: true);
            }

            try
            {
                await _destinationValidator.ValidateAsync(destination, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (WebhookDestinationException exception)
            {
                return WebhookHttpResult.Failure(
                    null,
                    $"Destination rejected: {exception.Message}",
                    WebhookFailureCategories.Security,
                    isPermanentFailure: true);
            }

            byte[] bodyBytes;
            try
            {
                bodyBytes = CreateBodyBytes(webhookEvent);
            }
            catch (JsonException)
            {
                return WebhookHttpResult.Failure(
                    null,
                    "Persisted event payload is invalid JSON.",
                    WebhookFailureCategories.Configuration,
                    isPermanentFailure: true);
            }

            var client = _httpClientFactory.CreateClient(WebhookHttpClient.Name);
            client.Timeout = Timeout.InfiniteTimeSpan;

            using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutSource.CancelAfter(TimeSpan.FromSeconds(Math.Max(1, timeoutSeconds)));

            var timestamp = _timeProvider.GetUtcNow().ToUnixTimeSeconds();

            using var request = new HttpRequestMessage(HttpMethod.Post, destination)
            {
                Content = new ByteArrayContent(bodyBytes)
            };
            request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
            request.Headers.TryAddWithoutValidation(WebhookSignature.EventIdHeader, webhookEvent.EventId.ToString());
            request.Headers.TryAddWithoutValidation(WebhookSignature.LegacyEventIdHeader, webhookEvent.EventId.ToString());
            request.Headers.TryAddWithoutValidation(WebhookSignature.TimestampHeader, timestamp.ToString(System.Globalization.CultureInfo.InvariantCulture));
            request.Headers.TryAddWithoutValidation(
                WebhookSignature.SignatureHeader,
                WebhookSignature.CreateSignatureHeader(bodyBytes, signingSecret, timestamp));

            try
            {
                using var response = await client.SendAsync(request, timeoutSource.Token);
                var statusCode = (int)response.StatusCode;

                if (response.IsSuccessStatusCode)
                {
                    return WebhookHttpResult.Success(statusCode);
                }

                return WebhookHttpResult.Failure(
                    statusCode,
                    $"HTTP status {statusCode}.",
                    WebhookFailureCategories.HttpStatus,
                    retryAfterUtc: ResolveRetryAfterUtc(response.Headers.RetryAfter));
            }
            catch (OperationCanceledException)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }

                return WebhookHttpResult.Failure(
                    null,
                    "Request timed out.",
                    WebhookFailureCategories.Timeout);
            }
            catch (HttpRequestException)
            {
                return WebhookHttpResult.Failure(
                    null,
                    "Network error.",
                    WebhookFailureCategories.Network);
            }
        }

        private DateTime? ResolveRetryAfterUtc(System.Net.Http.Headers.RetryConditionHeaderValue retryAfter)
        {
            if (retryAfter == null)
            {
                return null;
            }

            if (retryAfter.Delta.HasValue)
            {
                return _timeProvider.GetUtcNow().UtcDateTime.Add(retryAfter.Delta.Value);
            }

            if (retryAfter.Date.HasValue)
            {
                return retryAfter.Date.Value.UtcDateTime;
            }

            return null;
        }

        private static byte[] CreateBodyBytes(WebhookEvent webhookEvent)
        {
            using var payloadDocument = JsonDocument.Parse(string.IsNullOrWhiteSpace(webhookEvent.Payload) ? "null" : webhookEvent.Payload);

            var envelope = new WebhookHttpEnvelope
            {
                EventId = webhookEvent.EventId,
                EventType = webhookEvent.EventType,
                OccurredUtc = webhookEvent.OccurredUtc,
                SiteId = webhookEvent.SiteId,
                ModuleId = webhookEvent.ModuleId,
                SchemaVersion = webhookEvent.SchemaVersion,
                Payload = payloadDocument.RootElement.Clone()
            };

            var json = JsonSerializer.Serialize(envelope, _serializerOptions);
            return Encoding.UTF8.GetBytes(json);
        }

        private sealed class WebhookHttpEnvelope
        {
            public Guid EventId { get; set; }

            public string EventType { get; set; }

            public DateTime OccurredUtc { get; set; }

            public int SiteId { get; set; }

            public int? ModuleId { get; set; }

            public int SchemaVersion { get; set; }

            [JsonPropertyName("payload")]
            public JsonElement Payload { get; set; }
        }
    }
}
