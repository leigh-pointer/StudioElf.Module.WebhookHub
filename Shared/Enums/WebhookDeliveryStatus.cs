namespace StudioElf.Module.WebhookHub.Enums
{
    /// <summary>
    /// The delivery lifecycle state of a webhook delivery record.
    /// </summary>
    public enum WebhookDeliveryStatus
    {
        /// <summary>
        /// The delivery is persisted and waiting for processing.
        /// </summary>
        Pending = 0,

        /// <summary>
        /// A worker has claimed the delivery.
        /// </summary>
        Processing = 1,

        /// <summary>
        /// The endpoint accepted the delivery.
        /// </summary>
        Succeeded = 2,

        /// <summary>
        /// The last attempt failed and another attempt is scheduled.
        /// </summary>
        RetryScheduled = 3,

        /// <summary>
        /// The delivery reached a permanent failure or exhausted its retries.
        /// </summary>
        Failed = 4
    }
}
