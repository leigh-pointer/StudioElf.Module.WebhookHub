namespace StudioElf.WebhookHub.Abstractions
{
    /// <summary>
    /// Optional context supplied by a publishing module.
    /// </summary>
    /// <remarks>
    /// Site identity is never supplied by a publisher. It is resolved from the ambient
    /// Oqtane site context by the Hub so that site isolation cannot be bypassed.
    /// </remarks>
    public sealed class WebhookEventPublishContext
    {
        /// <summary>
        /// The originating Oqtane module, where applicable.
        /// </summary>
        public int? ModuleId { get; init; }
    }
}
