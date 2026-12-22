using System;
using System.Threading;
using System.Threading.Tasks;
using StudioElf.Module.WebhookHub.Models;

namespace StudioElf.Module.WebhookHub.Delivery
{
    /// <summary>
    /// Sends persisted webhook events to their destination over HTTP.
    /// </summary>
    public interface IWebhookHttpTransport
    {
        /// <summary>
        /// Sends the persisted event envelope for a claimed delivery, signed with the
        /// endpoint signing secret.
        /// </summary>
        Task<WebhookHttpResult> SendAsync(
            WebhookEvent webhookEvent,
            WebhookDelivery delivery,
            int timeoutSeconds,
            string signingSecret,
            CancellationToken cancellationToken = default);
    }

    /// <summary>
    /// Result of one HTTP delivery attempt.
    /// </summary>
    public sealed class WebhookHttpResult
    {
        public bool Succeeded { get; init; }

        public int? StatusCode { get; init; }

        public string Error { get; init; }

        /// <summary>
        /// Sanitised failure category, when the attempt failed.
        /// </summary>
        public string FailureCategory { get; init; }

        /// <summary>
        /// True when the failure must not be retried (for example an invalid or
        /// prohibited destination, or an unreadable persisted payload).
        /// </summary>
        public bool IsPermanentFailure { get; init; }

        /// <summary>
        /// Optional UTC time supplied by the destination through Retry-After.
        /// </summary>
        public DateTime? RetryAfterUtc { get; init; }

        public static WebhookHttpResult Success(int statusCode) => new()
        {
            Succeeded = true,
            StatusCode = statusCode
        };

        public static WebhookHttpResult Failure(
            int? statusCode,
            string error,
            string failureCategory = WebhookFailureCategories.Unexpected,
            bool isPermanentFailure = false,
            DateTime? retryAfterUtc = null) => new()
        {
            Succeeded = false,
            StatusCode = statusCode,
            Error = error,
            FailureCategory = failureCategory,
            IsPermanentFailure = isPermanentFailure,
            RetryAfterUtc = retryAfterUtc
        };
    }
}
