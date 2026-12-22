using System;

namespace StudioElf.Module.WebhookHub.Delivery
{
    /// <summary>
    /// Decision returned by the retry policy for a failed attempt.
    /// </summary>
    public sealed class WebhookRetryDecision
    {
        public bool ShouldRetry { get; init; }

        public int AttemptNumber { get; init; }

        public DateTime NextAttemptUtc { get; init; }
    }

    /// <summary>
    /// Bounded exponential backoff with deterministic jitter and Retry-After support.
    /// </summary>
    public sealed class WebhookRetryPolicy
    {
        private readonly WebhookDeliveryWorkerOptions _options;

        public WebhookRetryPolicy(WebhookDeliveryWorkerOptions options)
        {
            _options = options;
        }

        /// <summary>
        /// Evaluates whether the attempt that just failed may be retried and when.
        /// </summary>
        /// <param name="currentAttemptCount">Attempts completed before the failed attempt.</param>
        /// <param name="deliveryKey">Stable key used to derive deterministic jitter.</param>
        /// <param name="utcNow">UTC time of the failed attempt.</param>
        /// <param name="retryAfterUtc">Optional Retry-After time supplied by the destination.</param>
        public WebhookRetryDecision Evaluate(
            int currentAttemptCount,
            Guid deliveryKey,
            DateTime utcNow,
            DateTime? retryAfterUtc = null)
        {
            var attemptNumber = currentAttemptCount + 1;
            var maxAttempts = Math.Max(1, _options.MaxAttempts);

            if (attemptNumber >= maxAttempts)
            {
                return new WebhookRetryDecision
                {
                    ShouldRetry = false,
                    AttemptNumber = attemptNumber,
                    NextAttemptUtc = utcNow
                };
            }

            var baseDelay = Math.Max(1, _options.BaseRetryDelaySeconds);
            var maxDelay = Math.Max(1, _options.MaxRetryDelaySeconds);

            var rawDelay = (double)baseDelay;
            for (var index = 1; index < attemptNumber && rawDelay < maxDelay; index++)
            {
                rawDelay *= 2;
            }

            rawDelay = Math.Min(rawDelay, maxDelay);

            var jitterPercent = Math.Clamp(_options.RetryJitterPercent, 0, 100);
            var jitterFraction = GetDeterministicFraction(deliveryKey);
            var jitterRange = jitterPercent / 100.0;
            var jitterFactor = 1.0 - jitterRange + (2.0 * jitterRange * jitterFraction);

            var delaySeconds = rawDelay * jitterFactor;

            if (retryAfterUtc.HasValue && retryAfterUtc.Value > utcNow)
            {
                var retryAfterSeconds = (retryAfterUtc.Value - utcNow).TotalSeconds;
                delaySeconds = Math.Max(delaySeconds, retryAfterSeconds);
            }

            delaySeconds = Math.Min(delaySeconds, maxDelay);
            delaySeconds = Math.Max(delaySeconds, 1);

            return new WebhookRetryDecision
            {
                ShouldRetry = true,
                AttemptNumber = attemptNumber,
                NextAttemptUtc = utcNow.AddSeconds(delaySeconds)
            };
        }

        private static double GetDeterministicFraction(Guid key)
        {
            var bytes = key.ToByteArray();
            var low = BitConverter.ToUInt64(bytes, 0);
            var high = BitConverter.ToUInt64(bytes, 8);
            var mixed = low ^ high;
            return (mixed % 10000UL) / 10000.0;
        }
    }
}
