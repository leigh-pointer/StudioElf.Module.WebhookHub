using System;

namespace StudioElf.Module.WebhookHubExamples.Business.Events
{
    /// <summary>
    /// Published after a helpdesk ticket is created successfully.
    /// </summary>
    public sealed class TicketCreatedEvent
    {
        public int TicketId { get; set; }

        public string Subject { get; set; } = string.Empty;

        public string Priority { get; set; } = "Normal";

        public DateTime CreatedUtc { get; set; }
    }
}
