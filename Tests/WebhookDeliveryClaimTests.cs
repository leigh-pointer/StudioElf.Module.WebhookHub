using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using StudioElf.Module.WebhookHub.Enums;

namespace StudioElf.Module.WebhookHub.Tests;

public class WebhookDeliveryClaimTests : IDisposable
{
    private readonly DeliveryTestDatabase _database = new();

    [Fact]
    public async Task PendingDelivery_CanBeClaimed()
    {
        var seeded = await _database.SeedDeliveryAsync();
        var leaseDuration = TimeSpan.FromSeconds(60);

        var claimed = await _database.Deliveries.ClaimDeliveriesAsync(10, leaseDuration);

        var delivery = Assert.Single(claimed);
        Assert.Equal(seeded.WebhookDeliveryId, delivery.WebhookDeliveryId);
        Assert.Equal(WebhookDeliveryStatus.Processing, delivery.Status);
        Assert.NotNull(delivery.LeaseId);
        Assert.NotEqual(Guid.Empty, delivery.LeaseId!.Value);
        Assert.Equal(_database.TimeProvider.UtcNow.UtcDateTime.AddSeconds(60), delivery.LeaseUntilUtc);
        Assert.Equal(DateTimeKind.Utc, delivery.LeaseUntilUtc!.Value.Kind);

        var persisted = await _database.Deliveries.GetDeliveryAsync(seeded.WebhookDeliveryId, 1);
        Assert.Equal(WebhookDeliveryStatus.Processing, persisted.Status);
        Assert.Equal(delivery.LeaseId, persisted.LeaseId);
    }

    [Fact]
    public async Task SecondWorker_CannotClaimActiveLease()
    {
        await _database.SeedDeliveryAsync();

        var first = await _database.Deliveries.ClaimDeliveriesAsync(10, TimeSpan.FromSeconds(60));
        var second = await _database.Deliveries.ClaimDeliveriesAsync(10, TimeSpan.FromSeconds(60));

        Assert.Single(first);
        Assert.Empty(second);
    }

    [Fact]
    public async Task ExpiredProcessingLease_CanBeReclaimedWithNewLeaseId()
    {
        var now = _database.TimeProvider.GetUtcNow().UtcDateTime;
        var oldLeaseId = Guid.NewGuid();
        var seeded = await _database.SeedDeliveryAsync(
            status: WebhookDeliveryStatus.Processing,
            leaseUntilUtc: now.AddMinutes(-1),
            leaseId: oldLeaseId);

        var claimed = await _database.Deliveries.ClaimDeliveriesAsync(10, TimeSpan.FromSeconds(60));

        var delivery = Assert.Single(claimed);
        Assert.Equal(seeded.WebhookDeliveryId, delivery.WebhookDeliveryId);
        Assert.NotEqual(oldLeaseId, delivery.LeaseId);
        Assert.Equal(now.AddSeconds(60), delivery.LeaseUntilUtc);
    }

    [Fact]
    public async Task Claim_DoesNotTakeFuturePendingOrActiveProcessing()
    {
        var now = _database.TimeProvider.GetUtcNow().UtcDateTime;
        await _database.SeedDeliveryAsync(nextAttemptUtc: now.AddMinutes(5));
        await _database.SeedDeliveryAsync(
            status: WebhookDeliveryStatus.Processing,
            leaseUntilUtc: now.AddMinutes(5),
            leaseId: Guid.NewGuid());

        var claimed = await _database.Deliveries.ClaimDeliveriesAsync(10, TimeSpan.FromSeconds(60));

        Assert.Empty(claimed);
    }

    [Fact]
    public async Task RetryScheduledDelivery_IsClaimedWhenDue()
    {
        var now = _database.TimeProvider.GetUtcNow().UtcDateTime;
        var seeded = await _database.SeedDeliveryAsync(
            status: WebhookDeliveryStatus.RetryScheduled,
            nextAttemptUtc: now.AddSeconds(-1));

        var claimed = await _database.Deliveries.ClaimDeliveriesAsync(10, TimeSpan.FromSeconds(60));

        var delivery = Assert.Single(claimed);
        Assert.Equal(seeded.WebhookDeliveryId, delivery.WebhookDeliveryId);
        Assert.Equal(WebhookDeliveryStatus.Processing, delivery.Status);
        Assert.NotNull(delivery.LeaseId);
    }

    [Fact]
    public async Task RetryScheduledDelivery_InFutureIsNotClaimed()
    {
        var now = _database.TimeProvider.GetUtcNow().UtcDateTime;
        await _database.SeedDeliveryAsync(
            status: WebhookDeliveryStatus.RetryScheduled,
            nextAttemptUtc: now.AddMinutes(5));

        var claimed = await _database.Deliveries.ClaimDeliveriesAsync(10, TimeSpan.FromSeconds(60));

        Assert.Empty(claimed);
    }

    [Fact]
    public async Task StaleWorker_CannotCompleteReclaimedDelivery()
    {
        var seeded = await _database.SeedDeliveryAsync();
        var first = Assert.Single(await _database.Deliveries.ClaimDeliveriesAsync(1, TimeSpan.FromSeconds(60)));
        var firstLease = first.LeaseId!.Value;

        _database.TimeProvider.UtcNow = _database.TimeProvider.UtcNow.AddSeconds(61);
        var second = Assert.Single(await _database.Deliveries.ClaimDeliveriesAsync(1, TimeSpan.FromSeconds(60)));
        var secondLease = second.LeaseId!.Value;
        Assert.NotEqual(firstLease, secondLease);

        var attemptUtc = _database.TimeProvider.GetUtcNow().UtcDateTime;
        var staleCompleted = await _database.Deliveries.CompleteDeliveryAsync(
            seeded.WebhookDeliveryId,
            firstLease,
            WebhookDeliveryStatus.Succeeded,
            200,
            null,
            null,
            attemptUtc,
            attemptUtc,
            attemptUtc);

        Assert.False(staleCompleted);

        var persisted = await _database.Deliveries.GetDeliveryAsync(seeded.WebhookDeliveryId, 1);
        Assert.Equal(WebhookDeliveryStatus.Processing, persisted.Status);
        Assert.Equal(secondLease, persisted.LeaseId);
        Assert.Equal(0, persisted.AttemptCount);

        var currentCompleted = await _database.Deliveries.CompleteDeliveryAsync(
            seeded.WebhookDeliveryId,
            secondLease,
            WebhookDeliveryStatus.Succeeded,
            200,
            null,
            null,
            attemptUtc,
            attemptUtc,
            attemptUtc);

        Assert.True(currentCompleted);
        persisted = await _database.Deliveries.GetDeliveryAsync(seeded.WebhookDeliveryId, 1);
        Assert.Equal(WebhookDeliveryStatus.Succeeded, persisted.Status);
        Assert.Null(persisted.LeaseId);
        Assert.Null(persisted.LeaseUntilUtc);
    }

    [Fact]
    public async Task CompleteDeliveryAsync_RecordsSuccessAndUtcTimestamps()
    {
        var seeded = await _database.SeedDeliveryAsync();
        var claimed = Assert.Single(await _database.Deliveries.ClaimDeliveriesAsync(1, TimeSpan.FromSeconds(60)));
        var attemptUtc = _database.TimeProvider.GetUtcNow().UtcDateTime;

        var completed = await _database.Deliveries.CompleteDeliveryAsync(
            seeded.WebhookDeliveryId,
            claimed.LeaseId!.Value,
            WebhookDeliveryStatus.Succeeded,
            204,
            null,
            null,
            attemptUtc,
            attemptUtc,
            attemptUtc);

        Assert.True(completed);

        var persisted = await _database.Deliveries.GetDeliveryAsync(seeded.WebhookDeliveryId, 1);
        Assert.Equal(WebhookDeliveryStatus.Succeeded, persisted.Status);
        Assert.Equal(204, persisted.LastStatusCode);
        Assert.Null(persisted.LastError);
        Assert.Equal(1, persisted.AttemptCount);
        Assert.Equal(attemptUtc, persisted.LastAttemptUtc);
        Assert.Equal(attemptUtc, persisted.CompletedUtc);
        Assert.Equal(DateTimeKind.Utc, persisted.LastAttemptUtc!.Value.Kind);
        Assert.Equal(DateTimeKind.Utc, persisted.CompletedUtc!.Value.Kind);
        Assert.Null(persisted.LeaseId);
        Assert.Null(persisted.LeaseUntilUtc);
    }

    [Fact]
    public async Task CompleteDeliveryAsync_RecordsFailureWithoutCompletedTimestamp()
    {
        var seeded = await _database.SeedDeliveryAsync();
        var claimed = Assert.Single(await _database.Deliveries.ClaimDeliveriesAsync(1, TimeSpan.FromSeconds(60)));
        var attemptUtc = _database.TimeProvider.GetUtcNow().UtcDateTime;

        var completed = await _database.Deliveries.CompleteDeliveryAsync(
            seeded.WebhookDeliveryId,
            claimed.LeaseId!.Value,
            WebhookDeliveryStatus.Failed,
            503,
            "HTTP status 503.",
            "HttpStatus",
            attemptUtc,
            null,
            attemptUtc);

        Assert.True(completed);

        var persisted = await _database.Deliveries.GetDeliveryAsync(seeded.WebhookDeliveryId, 1);
        Assert.Equal(WebhookDeliveryStatus.Failed, persisted.Status);
        Assert.Equal(503, persisted.LastStatusCode);
        Assert.Equal("HTTP status 503.", persisted.LastError);
        Assert.Null(persisted.CompletedUtc);
        Assert.Equal(1, persisted.AttemptCount);
    }

    [Fact]
    public async Task MultipleWorkers_ClaimDifferentDeliveriesConcurrently()
    {
        var first = await _database.SeedDeliveryAsync();
        var second = await _database.SeedDeliveryAsync();

        var claims = await Task.WhenAll(
            _database.Deliveries.ClaimDeliveriesAsync(1, TimeSpan.FromSeconds(60)),
            _database.Deliveries.ClaimDeliveriesAsync(1, TimeSpan.FromSeconds(60)));

        var claimedIds = claims.SelectMany(item => item).Select(item => item.WebhookDeliveryId).ToList();
        Assert.Equal(2, claimedIds.Count);
        Assert.Equal(2, claimedIds.Distinct().Count());
        Assert.Contains(first.WebhookDeliveryId, claimedIds);
        Assert.Contains(second.WebhookDeliveryId, claimedIds);
    }

    [Fact]
    public async Task ClaimDeliveriesAsync_ObservesCancellation()
    {
        await _database.SeedDeliveryAsync();
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => _database.Deliveries.ClaimDeliveriesAsync(10, TimeSpan.FromSeconds(60), cancellation.Token));
    }

    public void Dispose()
    {
        _database.Dispose();
    }
}
