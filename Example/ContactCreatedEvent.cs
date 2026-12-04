namespace StudioElf.Module.WebhookHubExample
{
    /// <summary>
    /// Example business event published when a contact is created.
    /// </summary>
    public sealed class ContactCreatedEvent
    {
        /// <summary>
        /// The identifier of the created contact within the publishing module.
        /// </summary>
        public int ContactId { get; set; }

        /// <summary>
        /// The contact email address.
        /// </summary>
        public string Email { get; set; } = string.Empty;
    }
}
