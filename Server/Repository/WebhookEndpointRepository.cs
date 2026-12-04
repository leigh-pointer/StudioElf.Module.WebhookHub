using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Oqtane.Modules;

namespace StudioElf.Module.WebhookHub.Repository
{
    public class WebhookEndpointRepository : IWebhookEndpointRepository, ITransientService
    {
        private readonly IDbContextFactory<WebhookHubContext> _factory;

        public WebhookEndpointRepository(IDbContextFactory<WebhookHubContext> factory)
        {
            _factory = factory;
        }

        public async Task<IEnumerable<Models.WebhookEndpoint>> GetEndpointsAsync(
            int siteId,
            CancellationToken cancellationToken = default)
        {
            using var db = _factory.CreateDbContext();
            return await db.WebhookEndpoint
                .Where(item => item.SiteId == siteId)
                .OrderBy(item => item.Name)
                .AsNoTracking()
                .ToListAsync(cancellationToken);
        }

        public async Task<Models.WebhookEndpoint> GetEndpointAsync(
            int webhookEndpointId,
            int siteId,
            CancellationToken cancellationToken = default)
        {
            using var db = _factory.CreateDbContext();
            return await db.WebhookEndpoint
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    item => item.WebhookEndpointId == webhookEndpointId && item.SiteId == siteId,
                    cancellationToken);
        }

        public async Task<Models.WebhookEndpoint> AddEndpointAsync(
            Models.WebhookEndpoint endpoint,
            CancellationToken cancellationToken = default)
        {
            using var db = _factory.CreateDbContext();
            db.WebhookEndpoint.Add(endpoint);
            await db.SaveChangesAsync(cancellationToken);
            return endpoint;
        }

        public async Task<Models.WebhookEndpoint> UpdateEndpointAsync(
            Models.WebhookEndpoint endpoint,
            CancellationToken cancellationToken = default)
        {
            using var db = _factory.CreateDbContext();
            db.Entry(endpoint).State = EntityState.Modified;
            await db.SaveChangesAsync(cancellationToken);
            return endpoint;
        }

        public async Task DeleteEndpointAsync(
            int webhookEndpointId,
            int siteId,
            CancellationToken cancellationToken = default)
        {
            using var db = _factory.CreateDbContext();
            var endpoint = await db.WebhookEndpoint
                .FirstOrDefaultAsync(
                    item => item.WebhookEndpointId == webhookEndpointId && item.SiteId == siteId,
                    cancellationToken);

            if (endpoint != null)
            {
                db.WebhookEndpoint.Remove(endpoint);
                await db.SaveChangesAsync(cancellationToken);
            }
        }
    }
}
