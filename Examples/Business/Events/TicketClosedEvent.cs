using System;

namespace StudioElf.Module.WebhookHubExamples.Business.Events
{
    /// <summary>
    /// Published after a helpdesk ticket is closed successfully.
    /// </summary>
    public sealed class TicketClosedEvent
    {
        public int TicketId { get; set; }

        public string Resolution { get; set; } = string.Empty;

        public DateTime ClosedUtc { get; set; }
    }
}
