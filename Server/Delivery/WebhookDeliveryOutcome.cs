namespace StudioElf.Module.WebhookHub.Delivery
{
    /// <summary>
    /// Classification of one delivery attempt result.
    /// </summary>
    public enum WebhookDeliveryOutcome
    {
        /// <summary>
        /// The destination accepted the delivery.
        /// </summary>
        Succeeded,

        /// <summary>
        /// The failure is transient and another attempt may be scheduled.
        /// </summary>
        Retry,

        /// <summary>
        /// The failure is permanent and must not be retried.
        /// </summary>
        PermanentFailure
    }
}
