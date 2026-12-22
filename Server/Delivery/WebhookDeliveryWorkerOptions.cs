using System;
using Microsoft.Extensions.Configuration;

namespace StudioElf.Module.WebhookHub.Delivery
{
    /// <summary>
    /// Settings for the background webhook delivery worker and retry policy.
    /// </summary>
    public sealed class WebhookDeliveryWorkerOptions
    {
        /// <summary>
        /// Configuration section name. Keys: PollIntervalSeconds, BatchSize,
        /// LeaseDurationSeconds, DefaultTimeoutSeconds, MaxAttempts,
        /// BaseRetryDelaySeconds, MaxRetryDelaySeconds, RetryJitterPercent.
        /// </summary>
        public const string SectionName = "WebhookHub:Delivery";

        /// <summary>
        /// Delay between processing cycles when no more work is immediately available.
        /// </summary>
        public int PollIntervalSeconds { get; set; } = 5;

        /// <summary>
        /// Maximum number of deliveries claimed per processing cycle per tenant.
        /// </summary>
        public int BatchSize { get; set; } = 20;

        /// <summary>
        /// Duration of a delivery processing lease. Must exceed the maximum endpoint timeout.
        /// </summary>
        public int LeaseDurationSeconds { get; set; } = 660;

        /// <summary>
        /// Fallback HTTP timeout when the endpoint configuration is unavailable.
        /// </summary>
        public int DefaultTimeoutSeconds { get; set; } = 30;

        /// <summary>
        /// Maximum total delivery attempts, including the initial attempt.
        /// </summary>
        public int MaxAttempts { get; set; } = 5;

        /// <summary>
        /// Delay before the first retry. Doubles per consecutive retry up to the maximum delay.
        /// </summary>
        public int BaseRetryDelaySeconds { get; set; } = 30;

        /// <summary>
        /// Upper bound for any retry delay, including delays requested by Retry-After.
        /// </summary>
        public int MaxRetryDelaySeconds { get; set; } = 3600;

        /// <summary>
        /// Deterministic jitter applied to the exponential backoff, as a percentage (0-100).
        /// </summary>
        public int RetryJitterPercent { get; set; } = 20;

        /// <summary>
        /// Creates options from configuration, keeping defaults for missing or invalid values.
        /// </summary>
        public static WebhookDeliveryWorkerOptions FromConfiguration(IConfiguration configuration)
        {
            var options = new WebhookDeliveryWorkerOptions();

            if (configuration == null)
            {
                return options;
            }

            options.PollIntervalSeconds = ReadRange(configuration, "PollIntervalSeconds", options.PollIntervalSeconds, 0, int.MaxValue);
            options.BatchSize = ReadRange(configuration, "BatchSize", options.BatchSize, 1, int.MaxValue);
            options.LeaseDurationSeconds = ReadRange(configuration, "LeaseDurationSeconds", options.LeaseDurationSeconds, 1, int.MaxValue);
            options.DefaultTimeoutSeconds = ReadRange(configuration, "DefaultTimeoutSeconds", options.DefaultTimeoutSeconds, 1, int.MaxValue);
            options.MaxAttempts = ReadRange(configuration, "MaxAttempts", options.MaxAttempts, 1, int.MaxValue);
            options.BaseRetryDelaySeconds = ReadRange(configuration, "BaseRetryDelaySeconds", options.BaseRetryDelaySeconds, 1, int.MaxValue);
            options.MaxRetryDelaySeconds = ReadRange(configuration, "MaxRetryDelaySeconds", options.MaxRetryDelaySeconds, 1, int.MaxValue);
            options.RetryJitterPercent = ReadRange(configuration, "RetryJitterPercent", options.RetryJitterPercent, 0, 100);

            return options;
        }

        private static int ReadRange(IConfiguration configuration, string key, int defaultValue, int minimum, int maximum)
        {
            var value = configuration[$"{SectionName}:{key}"];
            if (int.TryParse(value, out var parsed) && parsed >= minimum && parsed <= maximum)
            {
                return parsed;
            }

            return defaultValue;
        }
    }
}
