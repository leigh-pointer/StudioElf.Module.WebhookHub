using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using StudioElf.Module.WebhookHub.Delivery;
using StudioElf.Module.WebhookHub.Enums;

namespace StudioElf.Module.WebhookHub.Tests;

public class WebhookDeliveryProcessorTests : IDisposable
{
    private readonly DeliveryTestDatabase _database = new();
    private readonly RecordingLogManager _log = new();
    private readonly FakeDestinationValidator _validator = new();

    private WebhookDeliveryProcessor CreateProcessor(
        RecordingHttpMessageHandler handler,
        WebhookDeliveryWorkerOptions? options = null)
    {
        var effectiveOptions = options ?? new WebhookDeliveryWorkerOptions
        {
            BatchSize = 10,
            LeaseDurationSeconds = 60,
            DefaultTimeoutSeconds = 30,
            PollIntervalSeconds = 1,
            MaxAttempts = 5,
            BaseRetryDelaySeconds = 30,
            MaxRetryDelaySeconds = 3600,
            RetryJitterPercent = 0
        };

        var transport = new WebhookHttpTransport(
            new FakeHttpClientFactory { Handler = handler },
            _validator,
            _database.TimeProvider);

        return new WebhookDeliveryProcessor(
            _database.Deliveries,
            _database.Events,
            _database.Subscriptions,
            _database.Endpoints,
            _database.Attempts,
            transport,
            new FakeSecretProtector(),
            new WebhookRetryPolicy(effectiveOptions),
            _log,
            _database.TimeProvider,
            effectiveOptions);
    }

    [Fact]
    public async Task ProcessBatchAsync_SuccessfulDeliveryUpdatesDeliveryAndRecordsAttempt()
    {
        var (webhookEvent, _, _, delivery) = await _database.SeedFullDeliveryAsync();
        var handler = RecordingHttpMessageHandler.Respond(HttpStatusCode.OK);
        var processor = CreateProcessor(handler);
        var now = _database.TimeProvider.GetUtcNow().UtcDateTime;

        var processed = await processor.ProcessBatchAsync(10);

        Assert.Equal(1, processed);

        var persisted = await _database.Deliveries.GetDeliveryAsync(delivery.WebhookDeliveryId, 1);
        Assert.Equal(WebhookDeliveryStatus.Succeeded, persisted.Status);
        Assert.Equal(1, persisted.AttemptCount);
        Assert.Equal(200, persisted.LastStatusCode);
        Assert.Null(persisted.LastError);
        Assert.Equal(now, persisted.LastAttemptUtc);
        Assert.Equal(now, persisted.CompletedUtc);
        Assert.Null(persisted.LeaseId);
        Assert.Null(persisted.LeaseUntilUtc);

        var attempt = Assert.Single(await _database.Attempts.GetAttemptsAsync(delivery.WebhookDeliveryId, 1));
        Assert.Equal(1, attempt.AttemptNumber);
        Assert.Equal(1, attempt.SiteId);
        Assert.True(attempt.Success);
        Assert.Equal(200, attempt.HttpStatusCode);
        Assert.Null(attempt.Error);
        Assert.Equal(now, attempt.StartedUtc);
        Assert.Equal(now, attempt.CompletedUtc);
        Assert.True(attempt.DurationMilliseconds >= 0);

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal(new Uri(delivery.DestinationUrl), request.RequestUri);
        Assert.Equal(webhookEvent.EventId.ToString(), request.Headers[WebhookSignature.EventIdHeader]);
        Assert.Equal(webhookEvent.EventId.ToString(), request.Headers[WebhookSignature.LegacyEventIdHeader]);

        var timestamp = long.Parse(request.Headers[WebhookSignature.TimestampHeader]);
        var expectedSignature = WebhookSignature.CreateSignatureHeader(
            Encoding.UTF8.GetBytes(request.Body),
            TestSigningSecret.Secret,
            timestamp);
        Assert.Equal(expectedSignature, request.Headers[WebhookSignature.SignatureHeader]);

        using var document = JsonDocument.Parse(request.Body);
        Assert.Equal(webhookEvent.EventId, document.RootElement.GetProperty("eventId").GetGuid());
        Assert.Equal(7, document.RootElement.GetProperty("payload").GetProperty("contactId").GetInt32());
        Assert.Contains(_validator.ValidatedUris, uri => uri == new Uri(delivery.DestinationUrl));
    }

    [Fact]
    public async Task ProcessBatchAsync_UsesDestinationSnapshotAfterEndpointChange()
    {
        var (_, endpoint, _, delivery) = await _database.SeedFullDeliveryAsync(
            destinationUrl: "https://snapshot.example.com/hook");
        endpoint.Url = "https://changed.example.com/hook";
        await _database.Endpoints.UpdateEndpointAsync(endpoint);

        var handler = RecordingHttpMessageHandler.Respond(HttpStatusCode.OK);
        var processor = CreateProcessor(handler);

        await processor.ProcessBatchAsync(10);

        Assert.Equal(
            new Uri(delivery.DestinationUrl),
            Assert.Single(handler.Requests).RequestUri);
    }

    [Fact]
    public async Task ProcessBatchAsync_TransientStatusSchedulesRetryAndContinuesBatch()
    {
        await _database.SeedFullDeliveryAsync();
        await _database.SeedFullDeliveryAsync();
        var handler = RecordingHttpMessageHandler.RespondSequence(HttpStatusCode.OK, HttpStatusCode.ServiceUnavailable);
        var processor = CreateProcessor(handler);
        var now = _database.TimeProvider.GetUtcNow().UtcDateTime;

        var processed = await processor.ProcessBatchAsync(10);

        Assert.Equal(2, processed);
        Assert.Equal(2, handler.Requests.Count);

        var deliveries = (await _database.Deliveries.GetDeliveriesAsync(1)).ToList();
        Assert.Single(deliveries, item => item.Status == WebhookDeliveryStatus.Succeeded);
        var retried = Assert.Single(deliveries, item => item.Status == WebhookDeliveryStatus.RetryScheduled);
        Assert.Equal(503, retried.LastStatusCode);
        Assert.Equal("HTTP status 503.", retried.LastError);
        Assert.Null(retried.CompletedUtc);
        Assert.Equal(1, retried.AttemptCount);
        Assert.Null(retried.LeaseId);
        Assert.Equal(now.AddSeconds(30), retried.NextAttemptUtc);

        var attempt = Assert.Single(await _database.Attempts.GetAttemptsAsync(retried.WebhookDeliveryId, 1));
        Assert.False(attempt.Success);
        Assert.Equal(503, attempt.HttpStatusCode);
        Assert.Equal("HTTP status 503.", attempt.Error);
        Assert.Equal(WebhookFailureCategories.HttpStatus, retried.LastFailureCategory);
        Assert.Equal(WebhookFailureCategories.HttpStatus, attempt.FailureCategory);
    }

    [Fact]
    public async Task ProcessBatchAsync_PermanentClientErrorMarksFailedWithoutRetry()
    {
        var (_, _, _, delivery) = await _database.SeedFullDeliveryAsync();
        var handler = RecordingHttpMessageHandler.Respond(HttpStatusCode.BadRequest);
        var processor = CreateProcessor(handler);

        await processor.ProcessBatchAsync(10);

        var persisted = await _database.Deliveries.GetDeliveryAsync(delivery.WebhookDeliveryId, 1);
        Assert.Equal(WebhookDeliveryStatus.Failed, persisted.Status);
        Assert.Equal(400, persisted.LastStatusCode);
        Assert.Equal("HTTP status 400.", persisted.LastError);
        Assert.Null(persisted.CompletedUtc);
        Assert.Equal(1, persisted.AttemptCount);
        Assert.Null(persisted.LeaseId);

        var attempt = Assert.Single(await _database.Attempts.GetAttemptsAsync(delivery.WebhookDeliveryId, 1));
        Assert.False(attempt.Success);
        Assert.Equal(400, attempt.HttpStatusCode);
    }

    [Fact]
    public async Task ProcessBatchAsync_NetworkErrorSchedulesRetryWithoutThrowing()
    {
        var (_, _, _, delivery) = await _database.SeedFullDeliveryAsync();
        var handler = RecordingHttpMessageHandler.Throw(new HttpRequestException("network down"));
        var processor = CreateProcessor(handler);
        var now = _database.TimeProvider.GetUtcNow().UtcDateTime;

        var processed = await processor.ProcessBatchAsync(10);

        Assert.Equal(1, processed);
        var persisted = await _database.Deliveries.GetDeliveryAsync(delivery.WebhookDeliveryId, 1);
        Assert.Equal(WebhookDeliveryStatus.RetryScheduled, persisted.Status);
        Assert.Null(persisted.LastStatusCode);
        Assert.Equal("Network error.", persisted.LastError);
        Assert.Equal(WebhookFailureCategories.Network, persisted.LastFailureCategory);
        Assert.Null(persisted.CompletedUtc);
        Assert.Equal(now.AddSeconds(30), persisted.NextAttemptUtc);
        Assert.Null(persisted.LeaseId);

        var attempt = Assert.Single(await _database.Attempts.GetAttemptsAsync(delivery.WebhookDeliveryId, 1));
        Assert.False(attempt.Success);
        Assert.Null(attempt.HttpStatusCode);
        Assert.Equal("Network error.", attempt.Error);
    }

    [Fact]
    public async Task ProcessBatchAsync_EventFromAnotherSiteIsNotDelivered()
    {
        var otherSiteEvent = await _database.SeedEventAsync(siteId: 2);
        var delivery = await _database.SeedDeliveryAsync(
            siteId: 1,
            eventId: otherSiteEvent.EventId,
            subscriptionId: 1,
            destinationUrl: "https://example.com/hook");
        var handler = RecordingHttpMessageHandler.Respond(HttpStatusCode.OK);
        var processor = CreateProcessor(handler);

        await processor.ProcessBatchAsync(10);

        var persisted = await _database.Deliveries.GetDeliveryAsync(delivery.WebhookDeliveryId, 1);
        Assert.Equal(WebhookDeliveryStatus.Failed, persisted.Status);
        Assert.Equal("Event not found for originating site.", persisted.LastError);
        Assert.Equal(1, persisted.AttemptCount);
        Assert.Empty(handler.Requests);

        var attempt = Assert.Single(await _database.Attempts.GetAttemptsAsync(delivery.WebhookDeliveryId, 1));
        Assert.False(attempt.Success);
        Assert.Equal("Event not found for originating site.", attempt.Error);
    }

    [Fact]
    public async Task ProcessBatchAsync_RetryScheduledDeliveryIsRetriedWhenDue()
    {
        var (_, _, _, delivery) = await _database.SeedFullDeliveryAsync();
        var handler = RecordingHttpMessageHandler.RespondSequence(
            HttpStatusCode.ServiceUnavailable,
            HttpStatusCode.OK);
        var processor = CreateProcessor(handler);
        var start = _database.TimeProvider.GetUtcNow().UtcDateTime;

        Assert.Equal(1, await processor.ProcessBatchAsync(10));

        var afterFirst = await _database.Deliveries.GetDeliveryAsync(delivery.WebhookDeliveryId, 1);
        Assert.Equal(WebhookDeliveryStatus.RetryScheduled, afterFirst.Status);
        Assert.Equal(start.AddSeconds(30), afterFirst.NextAttemptUtc);
        Assert.Equal(1, afterFirst.AttemptCount);

        Assert.Equal(0, await processor.ProcessBatchAsync(10));

        _database.TimeProvider.UtcNow = _database.TimeProvider.UtcNow.AddSeconds(31);
        var secondRunUtc = _database.TimeProvider.GetUtcNow().UtcDateTime;

        Assert.Equal(1, await processor.ProcessBatchAsync(10));

        var afterSecond = await _database.Deliveries.GetDeliveryAsync(delivery.WebhookDeliveryId, 1);
        Assert.Equal(WebhookDeliveryStatus.Succeeded, afterSecond.Status);
        Assert.Equal(2, afterSecond.AttemptCount);
        Assert.Equal(200, afterSecond.LastStatusCode);
        Assert.Null(afterSecond.LastError);
        Assert.Equal(secondRunUtc, afterSecond.CompletedUtc);
        Assert.Null(afterSecond.LeaseId);

        var attempts = (await _database.Attempts.GetAttemptsAsync(delivery.WebhookDeliveryId, 1)).ToList();
        Assert.Equal(2, attempts.Count);
        Assert.Equal(1, attempts[0].AttemptNumber);
        Assert.False(attempts[0].Success);
        Assert.Equal(503, attempts[0].HttpStatusCode);
        Assert.Equal(2, attempts[1].AttemptNumber);
        Assert.True(attempts[1].Success);
        Assert.Equal(200, attempts[1].HttpStatusCode);
        Assert.Equal(secondRunUtc, attempts[1].StartedUtc);
    }

    [Fact]
    public async Task ProcessBatchAsync_ExhaustsMaximumAttempts()
    {
        var (_, _, _, delivery) = await _database.SeedFullDeliveryAsync();
        var handler = RecordingHttpMessageHandler.Respond(HttpStatusCode.ServiceUnavailable);
        var options = CreateOptions(maxAttempts: 2);
        var processor = CreateProcessor(handler, options);

        Assert.Equal(1, await processor.ProcessBatchAsync(10));
        var first = await _database.Deliveries.GetDeliveryAsync(delivery.WebhookDeliveryId, 1);
        Assert.Equal(WebhookDeliveryStatus.RetryScheduled, first.Status);
        Assert.Equal(1, first.AttemptCount);

        _database.TimeProvider.UtcNow = _database.TimeProvider.UtcNow.AddSeconds(31);

        Assert.Equal(1, await processor.ProcessBatchAsync(10));
        var second = await _database.Deliveries.GetDeliveryAsync(delivery.WebhookDeliveryId, 1);
        Assert.Equal(WebhookDeliveryStatus.Failed, second.Status);
        Assert.Equal(2, second.AttemptCount);
        Assert.Equal(503, second.LastStatusCode);
        Assert.Null(second.CompletedUtc);
        Assert.Null(second.LeaseId);

        Assert.Equal(0, await processor.ProcessBatchAsync(10));
        Assert.Equal(2, (await _database.Attempts.GetAttemptsAsync(delivery.WebhookDeliveryId, 1)).Count());
    }

    [Fact]
    public async Task ProcessBatchAsync_RespectsRetryAfterHeader()
    {
        var (_, _, _, delivery) = await _database.SeedFullDeliveryAsync();
        var handler = new RecordingHttpMessageHandler((request, cancellationToken) =>
        {
            var response = new HttpResponseMessage((HttpStatusCode)429);
            response.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(120));
            return Task.FromResult(response);
        });
        var processor = CreateProcessor(handler);
        var now = _database.TimeProvider.GetUtcNow().UtcDateTime;

        await processor.ProcessBatchAsync(10);

        var persisted = await _database.Deliveries.GetDeliveryAsync(delivery.WebhookDeliveryId, 1);
        Assert.Equal(WebhookDeliveryStatus.RetryScheduled, persisted.Status);
        Assert.Equal(429, persisted.LastStatusCode);
        Assert.Equal(now.AddSeconds(120), persisted.NextAttemptUtc);
    }

    [Fact]
    public async Task ProcessBatchAsync_RetryAfterIsCappedByMaximumDelay()
    {
        var (_, _, _, delivery) = await _database.SeedFullDeliveryAsync();
        var handler = new RecordingHttpMessageHandler((request, cancellationToken) =>
        {
            var response = new HttpResponseMessage((HttpStatusCode)429);
            response.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(120));
            return Task.FromResult(response);
        });
        var options = CreateOptions(maxRetryDelaySeconds: 60);
        var processor = CreateProcessor(handler, options);
        var now = _database.TimeProvider.GetUtcNow().UtcDateTime;

        await processor.ProcessBatchAsync(10);

        var persisted = await _database.Deliveries.GetDeliveryAsync(delivery.WebhookDeliveryId, 1);
        Assert.Equal(WebhookDeliveryStatus.RetryScheduled, persisted.Status);
        Assert.Equal(now.AddSeconds(60), persisted.NextAttemptUtc);
    }

    [Fact]
    public async Task ProcessBatchAsync_RejectedDestinationIsPermanentFailure()
    {
        var (_, _, _, delivery) = await _database.SeedFullDeliveryAsync();
        _validator.Allow = false;
        var handler = RecordingHttpMessageHandler.Respond(HttpStatusCode.OK);
        var processor = CreateProcessor(handler);

        await processor.ProcessBatchAsync(10);

        var persisted = await _database.Deliveries.GetDeliveryAsync(delivery.WebhookDeliveryId, 1);
        Assert.Equal(WebhookDeliveryStatus.Failed, persisted.Status);
        Assert.StartsWith("Destination rejected", persisted.LastError, StringComparison.Ordinal);
        Assert.Equal(WebhookFailureCategories.Security, persisted.LastFailureCategory);
        Assert.Empty(handler.Requests);
        Assert.Equal(1, persisted.AttemptCount);

        var attempt = Assert.Single(await _database.Attempts.GetAttemptsAsync(delivery.WebhookDeliveryId, 1));
        Assert.False(attempt.Success);
        Assert.Null(attempt.HttpStatusCode);
        Assert.StartsWith("Destination rejected", attempt.Error, StringComparison.Ordinal);
        Assert.Equal(WebhookFailureCategories.Security, attempt.FailureCategory);
    }

    [Fact]
    public async Task ProcessBatchAsync_MissingEndpointSecretMarksFailedWithoutSending()
    {
        var (_, endpoint, _, delivery) = await _database.SeedFullDeliveryAsync();
        endpoint.ProtectedSecret = null;
        await _database.Endpoints.UpdateEndpointAsync(endpoint);
        var handler = RecordingHttpMessageHandler.Respond(HttpStatusCode.OK);
        var processor = CreateProcessor(handler);

        await processor.ProcessBatchAsync(10);

        var persisted = await _database.Deliveries.GetDeliveryAsync(delivery.WebhookDeliveryId, 1);
        Assert.Equal(WebhookDeliveryStatus.Failed, persisted.Status);
        Assert.Equal("Endpoint secret is not configured.", persisted.LastError);
        Assert.Equal(WebhookFailureCategories.Configuration, persisted.LastFailureCategory);
        Assert.Empty(handler.Requests);

        var attempt = Assert.Single(await _database.Attempts.GetAttemptsAsync(delivery.WebhookDeliveryId, 1));
        Assert.Equal(WebhookFailureCategories.Configuration, attempt.FailureCategory);
    }

    [Fact]
    public async Task ProcessBatchAsync_UndecryptableSecretMarksFailedWithoutRevealingDetails()
    {
        var (_, endpoint, _, delivery) = await _database.SeedFullDeliveryAsync();
        endpoint.ProtectedSecret = "corrupt-protected-value";
        await _database.Endpoints.UpdateEndpointAsync(endpoint);
        var handler = RecordingHttpMessageHandler.Respond(HttpStatusCode.OK);
        var processor = CreateProcessor(handler);

        await processor.ProcessBatchAsync(10);

        var persisted = await _database.Deliveries.GetDeliveryAsync(delivery.WebhookDeliveryId, 1);
        Assert.Equal(WebhookDeliveryStatus.Failed, persisted.Status);
        Assert.Equal("Endpoint secret could not be decrypted.", persisted.LastError);
        Assert.Equal(WebhookFailureCategories.Security, persisted.LastFailureCategory);
        Assert.DoesNotContain("corrupt-protected-value", persisted.LastError);
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task ProcessBatchAsync_RotationDuringQueuedDeliveryUsesCurrentSecret()
    {
        var (_, endpoint, _, delivery) = await _database.SeedFullDeliveryAsync();
        const string rotatedSecret = "rotated-signing-secret";
        endpoint.ProtectedSecret = FakeSecretProtector.Prefix + rotatedSecret;
        await _database.Endpoints.UpdateEndpointAsync(endpoint);
        var handler = RecordingHttpMessageHandler.Respond(HttpStatusCode.OK);
        var processor = CreateProcessor(handler);

        await processor.ProcessBatchAsync(10);

        var persisted = await _database.Deliveries.GetDeliveryAsync(delivery.WebhookDeliveryId, 1);
        Assert.Equal(WebhookDeliveryStatus.Succeeded, persisted.Status);

        var request = Assert.Single(handler.Requests);
        var timestamp = long.Parse(request.Headers[WebhookSignature.TimestampHeader]);
        var body = Encoding.UTF8.GetBytes(request.Body);
        Assert.Equal(
            WebhookSignature.CreateSignatureHeader(body, rotatedSecret, timestamp),
            request.Headers[WebhookSignature.SignatureHeader]);
        Assert.NotEqual(
            WebhookSignature.CreateSignatureHeader(body, TestSigningSecret.Secret, timestamp),
            request.Headers[WebhookSignature.SignatureHeader]);
    }

    [Fact]
    public async Task ProcessBatchAsync_RespectsEndpointTimeout()
    {
        var (_, _, _, delivery) = await _database.SeedFullDeliveryAsync(timeoutSeconds: 1);
        var handler = new RecordingHttpMessageHandler(async (request, cancellationToken) =>
        {
            await Task.Delay(TimeSpan.FromSeconds(5), cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK);
        });

        var processor = CreateProcessor(handler);
        await processor.ProcessBatchAsync(10);

        var persisted = await _database.Deliveries.GetDeliveryAsync(delivery.WebhookDeliveryId, 1);
        Assert.Equal(WebhookDeliveryStatus.RetryScheduled, persisted.Status);
        Assert.Null(persisted.LastStatusCode);
        Assert.Equal("Request timed out.", persisted.LastError);
        Assert.Null(persisted.LeaseId);
    }

    [Fact]
    public async Task ProcessBatchAsync_EmptyQueueReturnsZero()
    {
        var processor = CreateProcessor(RecordingHttpMessageHandler.Respond(HttpStatusCode.OK));

        Assert.Equal(0, await processor.ProcessBatchAsync(10));
    }

    [Fact]
    public async Task ProcessBatchAsync_CancellationDuringSendLeavesProcessingForLeaseRecovery()
    {
        var (_, _, _, delivery) = await _database.SeedFullDeliveryAsync();
        var requestStarted = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

        var handler = new RecordingHttpMessageHandler(async (request, cancellationToken) =>
        {
            requestStarted.TrySetResult(true);
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK);
        });

        var processor = CreateProcessor(handler);
        using var cancellation = new CancellationTokenSource();

        var processingTask = processor.ProcessBatchAsync(10, cancellation.Token);
        await requestStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => processingTask);

        var persisted = await _database.Deliveries.GetDeliveryAsync(delivery.WebhookDeliveryId, 1);
        Assert.Equal(WebhookDeliveryStatus.Processing, persisted.Status);
        Assert.NotNull(persisted.LeaseId);
        var abandonedLeaseId = persisted.LeaseId!.Value;
        Assert.Empty(await _database.Attempts.GetAttemptsAsync(delivery.WebhookDeliveryId, 1));

        _database.TimeProvider.UtcNow = _database.TimeProvider.UtcNow.AddSeconds(61);
        var reclaimed = Assert.Single(
            await _database.Deliveries.ClaimDeliveriesAsync(10, TimeSpan.FromSeconds(60)));

        Assert.Equal(delivery.WebhookDeliveryId, reclaimed.WebhookDeliveryId);
        Assert.NotEqual(abandonedLeaseId, reclaimed.LeaseId);
        Assert.Equal(0, reclaimed.AttemptCount);
    }

    private static WebhookDeliveryWorkerOptions CreateOptions(
        int maxAttempts = 5,
        int baseRetryDelaySeconds = 30,
        int maxRetryDelaySeconds = 3600)
    {
        return new WebhookDeliveryWorkerOptions
        {
            BatchSize = 10,
            LeaseDurationSeconds = 60,
            DefaultTimeoutSeconds = 30,
            PollIntervalSeconds = 1,
            MaxAttempts = maxAttempts,
            BaseRetryDelaySeconds = baseRetryDelaySeconds,
            MaxRetryDelaySeconds = maxRetryDelaySeconds,
            RetryJitterPercent = 0
        };
    }

    public void Dispose()
    {
        _database.Dispose();
    }
}
