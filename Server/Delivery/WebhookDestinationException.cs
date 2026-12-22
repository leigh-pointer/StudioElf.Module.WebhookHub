using System;

namespace StudioElf.Module.WebhookHub.Delivery
{
    /// <summary>
    /// Raised when a webhook destination fails outbound safety validation.
    /// </summary>
    public sealed class WebhookDestinationException : Exception
    {
        public WebhookDestinationException(string message) : base(message)
        {
        }

        public WebhookDestinationException(string message, Exception innerException) : base(message, innerException)
        {
        }
    }
}
