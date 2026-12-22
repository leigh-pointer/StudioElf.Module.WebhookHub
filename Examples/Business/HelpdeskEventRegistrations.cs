using System.Collections.Generic;
using StudioElf.Module.WebhookHubExamples.Business.Events;
using StudioElf.WebhookHub.Abstractions;

namespace StudioElf.Module.WebhookHubExamples.Business
{
    /// <summary>
    /// Event type registrations for the example helpdesk module.
    /// </summary>
    /// <remarks>
    /// Register these descriptors during Oqtane server startup:
    /// services.AddSingleton(HelpdeskEventRegistrations.CreateTicketCreated());
    /// services.AddSingleton(HelpdeskEventRegistrations.CreateTicketClosed());
    /// </remarks>
    public static class HelpdeskEventRegistrations
    {
        public const string Publisher = "StudioElf.Module.Helpdesk";

        public static WebhookEventRegistration CreateTicketCreated()
        {
            return new WebhookEventRegistration(
                typeof(TicketCreatedEvent),
                "helpdesk.ticket.created",
                schemaVersion: 1,
                displayName: "Ticket created",
                description: "Published after a helpdesk ticket is created.",
                publisher: Publisher);
        }

        public static WebhookEventRegistration CreateTicketClosed()
        {
            return new WebhookEventRegistration(
                typeof(TicketClosedEvent),
                "helpdesk.ticket.closed",
                schemaVersion: 1,
                displayName: "Ticket closed",
                description: "Published after a helpdesk ticket is closed.",
                publisher: Publisher);
        }

        public static IReadOnlyList<WebhookEventRegistration> CreateAll()
        {
            return new[]
            {
                CreateTicketCreated(),
                CreateTicketClosed()
            };
        }
    }
}
