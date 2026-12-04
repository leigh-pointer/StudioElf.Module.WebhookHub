using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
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

        public async Task<Models.WebhookEvent> AddEventAsync(
            Models.WebhookEvent webhookEvent,
            CancellationToken cancellationToken = default)
        {
            using var db = _factory.CreateDbContext();
            db.WebhookEvent.Add(webhookEvent);
            await db.SaveChangesAsync(cancellationToken);
            return webhookEvent;
        }

        public async Task<Models.WebhookEvent> GetEventAsync(
            Guid eventId,
            int siteId,
            CancellationToken cancellationToken = default)
        {
            using var db = _factory.CreateDbContext();
            return await db.WebhookEvent
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.EventId == eventId && item.SiteId == siteId, cancellationToken);
        }

        public async Task<IEnumerable<Models.WebhookEvent>> GetEventsAsync(
            int siteId,
            CancellationToken cancellationToken = default)
        {
            using var db = _factory.CreateDbContext();
            return await db.WebhookEvent
                .Where(item => item.SiteId == siteId)
                .OrderByDescending(item => item.WebhookEventId)
                .AsNoTracking()
                .ToListAsync(cancellationToken);
        }
    }
}
