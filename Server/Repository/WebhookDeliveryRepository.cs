using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Oqtane.Modules;
using StudioElf.Module.WebhookHub.Enums;

namespace StudioElf.Module.WebhookHub.Repository
{
    public class WebhookDeliveryRepository : IWebhookDeliveryRepository, ITransientService
    {
        private readonly IDbContextFactory<WebhookHubContext> _factory;
        private readonly TimeProvider _timeProvider;

        public WebhookDeliveryRepository(
            IDbContextFactory<WebhookHubContext> factory,
            TimeProvider timeProvider = null)
        {
            _factory = factory;
            _timeProvider = timeProvider ?? TimeProvider.System;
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

        public async Task<IReadOnlyCollection<Models.WebhookDelivery>> ClaimDeliveriesAsync(
            int batchSize,
            TimeSpan leaseDuration,
            CancellationToken cancellationToken = default)
        {
            if (batchSize <= 0 || leaseDuration <= TimeSpan.Zero)
            {
                return Array.Empty<Models.WebhookDelivery>();
            }

            var now = _timeProvider.GetUtcNow().UtcDateTime;
            var leaseUntil = now.Add(leaseDuration);

            using var db = _factory.CreateDbContext();

            var candidateIds = await db.WebhookDelivery
                .AsNoTracking()
                .Where(item =>
                    ((item.Status == WebhookDeliveryStatus.Pending || item.Status == WebhookDeliveryStatus.RetryScheduled)
                        && item.NextAttemptUtc <= now)
                    || (item.Status == WebhookDeliveryStatus.Processing
                        && item.LeaseUntilUtc != null
                        && item.LeaseUntilUtc <= now))
                .OrderBy(item => item.NextAttemptUtc)
                .ThenBy(item => item.WebhookDeliveryId)
                .Select(item => item.WebhookDeliveryId)
                .Take(batchSize)
                .ToListAsync(cancellationToken);

            if (candidateIds.Count == 0)
            {
                return Array.Empty<Models.WebhookDelivery>();
            }

            var claimedLeases = new Dictionary<int, Guid>();

            foreach (var deliveryId in candidateIds)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var leaseId = Guid.NewGuid();

                // Conditional update: the row is only claimed if it is still eligible at
                // update time. Concurrent workers race on this update; exactly one wins.
                var affected = await db.WebhookDelivery
                    .Where(item => item.WebhookDeliveryId == deliveryId
                        && (((item.Status == WebhookDeliveryStatus.Pending || item.Status == WebhookDeliveryStatus.RetryScheduled)
                                && item.NextAttemptUtc <= now)
                            || (item.Status == WebhookDeliveryStatus.Processing
                                && item.LeaseUntilUtc != null
                                && item.LeaseUntilUtc <= now)))
                    .ExecuteUpdateAsync(
                        setters => setters
                            .SetProperty(item => item.Status, WebhookDeliveryStatus.Processing)
                            .SetProperty(item => item.LeaseId, leaseId)
                            .SetProperty(item => item.LeaseUntilUtc, leaseUntil)
                            .SetProperty(item => item.ModifiedOn, now),
                        cancellationToken);

                if (affected == 1)
                {
                    claimedLeases.Add(deliveryId, leaseId);
                }
            }

            if (claimedLeases.Count == 0)
            {
                return Array.Empty<Models.WebhookDelivery>();
            }

            var claimedIds = claimedLeases.Keys.ToList();
            var rows = await db.WebhookDelivery
                .AsNoTracking()
                .Where(item => claimedIds.Contains(item.WebhookDeliveryId))
                .ToListAsync(cancellationToken);

            return rows
                .Where(item => item.LeaseId.HasValue
                    && claimedLeases.TryGetValue(item.WebhookDeliveryId, out var leaseId)
                    && item.LeaseId.Value == leaseId)
                .OrderBy(item => item.NextAttemptUtc)
                .ThenBy(item => item.WebhookDeliveryId)
                .ToList();
        }

        public async Task<bool> CompleteDeliveryAsync(
            int webhookDeliveryId,
            Guid leaseId,
            WebhookDeliveryStatus status,
            int? statusCode,
            string error,
            string failureCategory,
            DateTime lastAttemptUtc,
            DateTime? completedUtc,
            DateTime nextAttemptUtc,
            CancellationToken cancellationToken = default)
        {
            using var db = _factory.CreateDbContext();

            // Lease-conditional update: a stale worker whose lease was reclaimed cannot
            // overwrite the newer processing state.
            var affected = await db.WebhookDelivery
                .Where(item => item.WebhookDeliveryId == webhookDeliveryId
                    && item.LeaseId == leaseId
                    && item.Status == WebhookDeliveryStatus.Processing)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(item => item.Status, status)
                        .SetProperty(item => item.LastStatusCode, statusCode)
                        .SetProperty(item => item.LastError, error)
                        .SetProperty(item => item.LastFailureCategory, failureCategory)
                        .SetProperty(item => item.LastAttemptUtc, lastAttemptUtc)
                        .SetProperty(item => item.CompletedUtc, completedUtc)
                        .SetProperty(item => item.NextAttemptUtc, nextAttemptUtc)
                        .SetProperty(item => item.AttemptCount, item => item.AttemptCount + 1)
                        .SetProperty(item => item.LeaseId, (Guid?)null)
                        .SetProperty(item => item.LeaseUntilUtc, (DateTime?)null)
                        .SetProperty(item => item.ModifiedOn, lastAttemptUtc),
                    cancellationToken);

            return affected == 1;
        }

        public async Task<bool> RequeueFailedDeliveryAsync(
            int webhookDeliveryId,
            int siteId,
            DateTime nextAttemptUtc,
            CancellationToken cancellationToken = default)
        {
            using var db = _factory.CreateDbContext();

            // Conditional update prevents simultaneous manual retry requests from
            // requeueing the same failed delivery twice.
            var affected = await db.WebhookDelivery
                .Where(item => item.WebhookDeliveryId == webhookDeliveryId
                    && item.SiteId == siteId
                    && item.Status == WebhookDeliveryStatus.Failed)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(item => item.Status, WebhookDeliveryStatus.RetryScheduled)
                        .SetProperty(item => item.NextAttemptUtc, nextAttemptUtc)
                        .SetProperty(item => item.CompletedUtc, (DateTime?)null)
                        .SetProperty(item => item.LeaseId, (Guid?)null)
                        .SetProperty(item => item.LeaseUntilUtc, (DateTime?)null)
                        .SetProperty(item => item.ModifiedOn, nextAttemptUtc),
                    cancellationToken);

            return affected == 1;
        }

        public async Task<int> ClearDeliveriesAsync(
            int siteId,
            CancellationToken cancellationToken = default)
        {
            using var db = _factory.CreateDbContext();
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

            // Attempts are deleted explicitly for the site before deliveries so the
            // operation does not depend on provider-specific cascade behaviour.
            await db.WebhookDeliveryAttempt
                .Where(item => item.SiteId == siteId)
                .ExecuteDeleteAsync(cancellationToken);

            var deletedDeliveries = await db.WebhookDelivery
                .Where(item => item.SiteId == siteId)
                .ExecuteDeleteAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);
            return deletedDeliveries;
        }
    }
}
