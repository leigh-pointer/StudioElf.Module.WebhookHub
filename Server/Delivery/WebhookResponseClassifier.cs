using System;

namespace StudioElf.Module.WebhookHub.Delivery
{
    /// <summary>
    /// Classifies HTTP delivery results into success, retryable failure or permanent failure.
    /// </summary>
    public static class WebhookResponseClassifier
    {
        /// <summary>
        /// Classifies one transport result.
        /// </summary>
        public static WebhookDeliveryOutcome Classify(WebhookHttpResult result)
        {
            ArgumentNullException.ThrowIfNull(result);

            if (result.Succeeded)
            {
                return WebhookDeliveryOutcome.Succeeded;
            }

            if (result.IsPermanentFailure)
            {
                return WebhookDeliveryOutcome.PermanentFailure;
            }

            if (!result.StatusCode.HasValue)
            {
                // Connection failures and timeouts are transient.
                return WebhookDeliveryOutcome.Retry;
            }

            var statusCode = result.StatusCode.Value;

            if (statusCode == 408 || statusCode == 429 || statusCode >= 500)
            {
                return WebhookDeliveryOutcome.Retry;
            }

            return WebhookDeliveryOutcome.PermanentFailure;
        }
    }
}
