using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Oqtane.Modules;

namespace StudioElf.Module.WebhookHub.Repository
{
    public class WebhookDeliveryAttemptRepository : IWebhookDeliveryAttemptRepository, ITransientService
    {
        private readonly IDbContextFactory<WebhookHubContext> _factory;

        public WebhookDeliveryAttemptRepository(IDbContextFactory<WebhookHubContext> factory)
        {
            _factory = factory;
        }

        public async Task<IEnumerable<Models.WebhookDeliveryAttempt>> GetAttemptsAsync(
            int webhookDeliveryId,
            int siteId,
            CancellationToken cancellationToken = default)
        {
            using var db = _factory.CreateDbContext();
            return await db.WebhookDeliveryAttempt
                .Where(item => item.WebhookDeliveryId == webhookDeliveryId && item.SiteId == siteId)
                .OrderBy(item => item.AttemptNumber)
                .AsNoTracking()
                .ToListAsync(cancellationToken);
        }

        public async Task<Models.WebhookDeliveryAttempt> AddAttemptAsync(
            Models.WebhookDeliveryAttempt attempt,
            CancellationToken cancellationToken = default)
        {
            using var db = _factory.CreateDbContext();
            db.WebhookDeliveryAttempt.Add(attempt);
            await db.SaveChangesAsync(cancellationToken);
            return attempt;
        }
    }
}
