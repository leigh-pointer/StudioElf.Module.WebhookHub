using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using Oqtane.Modules;

namespace StudioElf.Module.WebhookHub.Repository
{
    /// <summary>
    /// Entity Framework implementation of <see cref="IWebhookEventRepository"/>.
    /// </summary>
    public class WebhookEventRepository : IWebhookEventRepository, ITransientService
    {
        private readonly IDbContextFactory<WebhookHubContext> _factory;

        public WebhookEventRepository(IDbContextFactory<WebhookHubContext> factory)
        {
            _factory = factory;
        }

        public Models.WebhookEvent AddEvent(Models.WebhookEvent webhookEvent)
        {
            using var db = _factory.CreateDbContext();
            db.WebhookEvent.Add(webhookEvent);
            db.SaveChanges();
            return webhookEvent;
        }

        public Models.WebhookEvent GetEvent(Guid eventId, int siteId)
        {
            using var db = _factory.CreateDbContext();
            return db.WebhookEvent
                .AsNoTracking()
                .FirstOrDefault(item => item.EventId == eventId && item.SiteId == siteId);
        }

        public IEnumerable<Models.WebhookEvent> GetEvents(int siteId)
        {
            using var db = _factory.CreateDbContext();
            return db.WebhookEvent
                .Where(item => item.SiteId == siteId)
                .OrderByDescending(item => item.WebhookEventId)
                .AsNoTracking()
                .ToList();
        }
    }
}
