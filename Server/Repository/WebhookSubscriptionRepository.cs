using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Oqtane.Modules;

namespace StudioElf.Module.WebhookHub.Repository
{
    public class WebhookSubscriptionRepository : IWebhookSubscriptionRepository, ITransientService
    {
        private readonly IDbContextFactory<WebhookHubContext> _factory;

        public WebhookSubscriptionRepository(IDbContextFactory<WebhookHubContext> factory)
        {
            _factory = factory;
        }

        public async Task<IEnumerable<Models.WebhookSubscription>> GetSubscriptionsAsync(
            int siteId,
            CancellationToken cancellationToken = default)
        {
            using var db = _factory.CreateDbContext();
            return await db.WebhookSubscription
                .Where(item => item.SiteId == siteId)
                .OrderBy(item => item.EventType)
                .AsNoTracking()
                .ToListAsync(cancellationToken);
        }

        public async Task<Models.WebhookSubscription> GetSubscriptionAsync(
            int webhookSubscriptionId,
            int siteId,
            CancellationToken cancellationToken = default)
        {
            using var db = _factory.CreateDbContext();
            return await db.WebhookSubscription
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    item => item.WebhookSubscriptionId == webhookSubscriptionId && item.SiteId == siteId,
                    cancellationToken);
        }

        public async Task<IEnumerable<Models.WebhookSubscription>> GetEnabledSubscriptionsAsync(
            int siteId,
            string eventType,
            CancellationToken cancellationToken = default)
        {
            using var db = _factory.CreateDbContext();
            return await db.WebhookSubscription
                .Where(item => item.SiteId == siteId && item.EventType == eventType && item.IsEnabled)
                .OrderBy(item => item.WebhookSubscriptionId)
                .AsNoTracking()
                .ToListAsync(cancellationToken);
        }

        public async Task<Models.WebhookSubscription> AddSubscriptionAsync(
            Models.WebhookSubscription subscription,
            CancellationToken cancellationToken = default)
        {
            using var db = _factory.CreateDbContext();
            db.WebhookSubscription.Add(subscription);
            await db.SaveChangesAsync(cancellationToken);
            return subscription;
        }

        public async Task<Models.WebhookSubscription> UpdateSubscriptionAsync(
            Models.WebhookSubscription subscription,
            CancellationToken cancellationToken = default)
        {
            using var db = _factory.CreateDbContext();
            db.Entry(subscription).State = EntityState.Modified;
            await db.SaveChangesAsync(cancellationToken);
            return subscription;
        }

        public async Task DeleteSubscriptionAsync(
            int webhookSubscriptionId,
            int siteId,
            CancellationToken cancellationToken = default)
        {
            using var db = _factory.CreateDbContext();
            var subscription = await db.WebhookSubscription
                .FirstOrDefaultAsync(
                    item => item.WebhookSubscriptionId == webhookSubscriptionId && item.SiteId == siteId,
                    cancellationToken);

            if (subscription != null)
            {
                db.WebhookSubscription.Remove(subscription);
                await db.SaveChangesAsync(cancellationToken);
            }
        }
    }
}
