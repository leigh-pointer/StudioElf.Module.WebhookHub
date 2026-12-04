using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Oqtane.Modules;

namespace StudioElf.Module.WebhookHub.Repository
{
    public class WebhookDeliveryRepository : IWebhookDeliveryRepository, ITransientService
    {
        private readonly IDbContextFactory<WebhookHubContext> _factory;

        public WebhookDeliveryRepository(IDbContextFactory<WebhookHubContext> factory)
        {
            _factory = factory;
        }

        public async Task<IEnumerable<Models.WebhookDelivery>> GetDeliveriesAsync(
            int siteId,
            CancellationToken cancellationToken = default)
        {
            using var db = _factory.CreateDbContext();
            return await db.WebhookDelivery
                .Where(item => item.SiteId == siteId)
                .OrderByDescending(item => item.WebhookDeliveryId)
                .AsNoTracking()
                .ToListAsync(cancellationToken);
        }

        public async Task<Models.WebhookDelivery> GetDeliveryAsync(
            int webhookDeliveryId,
            int siteId,
            CancellationToken cancellationToken = default)
        {
            using var db = _factory.CreateDbContext();
            return await db.WebhookDelivery
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    item => item.WebhookDeliveryId == webhookDeliveryId && item.SiteId == siteId,
                    cancellationToken);
        }

        public async Task<Models.WebhookDelivery> AddDeliveryAsync(
            Models.WebhookDelivery delivery,
            CancellationToken cancellationToken = default)
        {
            using var db = _factory.CreateDbContext();
            db.WebhookDelivery.Add(delivery);
            await db.SaveChangesAsync(cancellationToken);
            return delivery;
        }

        public async Task<Models.WebhookDelivery> UpdateDeliveryAsync(
            Models.WebhookDelivery delivery,
            CancellationToken cancellationToken = default)
        {
            using var db = _factory.CreateDbContext();
            db.Entry(delivery).State = EntityState.Modified;
            await db.SaveChangesAsync(cancellationToken);
            return delivery;
        }
    }
}
