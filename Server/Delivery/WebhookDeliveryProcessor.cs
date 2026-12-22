using System;
using System.Threading;
using System.Threading.Tasks;
using Oqtane.Enums;
using Oqtane.Infrastructure;
using Oqtane.Shared;
using StudioElf.Module.WebhookHub.Enums;
using StudioElf.Module.WebhookHub.Models;
using StudioElf.Module.WebhookHub.Repository;

namespace StudioElf.Module.WebhookHub.Delivery
{
    /// <summary>
    /// Claims eligible deliveries, performs controlled HTTP delivery, classifies
    /// results and schedules retries according to the retry policy.
    /// </summary>
    public class WebhookDeliveryProcessor : IWebhookDeliveryProcessor
    {
        private const int _maxTimeoutSeconds = 600;

        private readonly IWebhookDeliveryRepository _deliveries;
        private readonly IWebhookEventRepository _events;
        private readonly IWebhookSubscriptionRepository _subscriptions;
        private readonly IWebhookEndpointRepository _endpoints;
        private readonly IWebhookDeliveryAttemptRepository _attempts;
        private readonly IWebhookHttpTransport _transport;
        private readonly WebhookRetryPolicy _retryPolicy;
        private readonly ILogManager _logger;
        private readonly TimeProvider _timeProvider;
        private readonly WebhookDeliveryWorkerOptions _options;

        public WebhookDeliveryProcessor(
            IWebhookDeliveryRepository deliveries,
            IWebhookEventRepository events,
            IWebhookSubscriptionRepository subscriptions,
            IWebhookEndpointRepository endpoints,
            IWebhookDeliveryAttemptRepository attempts,
            IWebhookHttpTransport transport,
            WebhookRetryPolicy retryPolicy,
            ILogManager logger,
            TimeProvider timeProvider,
            WebhookDeliveryWorkerOptions options)
        {
            _deliveries = deliveries;
            _events = events;
            _subscriptions = subscriptions;
            _endpoints = endpoints;
            _attempts = attempts;
            _transport = transport;
            _retryPolicy = retryPolicy;
            _logger = logger;
            _timeProvider = timeProvider;
            _options = options;
        }

        public async Task<int> ProcessBatchAsync(int batchSize, CancellationToken cancellationToken = default)
        {
            var leaseDuration = TimeSpan.FromSeconds(Math.Max(1, _options.LeaseDurationSeconds));
            var claimed = await _deliveries.ClaimDeliveriesAsync(batchSize, leaseDuration, cancellationToken);

            foreach (var delivery in claimed)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    break;
                }

                try
                {
                    await ProcessDeliveryAsync(delivery, cancellationToken);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception exception)
                {
                    _logger.Log(
                        LogLevel.Error,
                        this,
                        LogFunction.Other,
                        exception,
                        "Webhook delivery processing failed {WebhookDeliveryId}",
                        delivery.WebhookDeliveryId);

                    await TryFailDeliveryAsync(delivery, "Unexpected delivery processing error.", cancellationToken);
                }
            }

            return claimed.Count;
        }

        private async Task ProcessDeliveryAsync(WebhookDelivery delivery, CancellationToken cancellationToken)
        {
            if (!delivery.LeaseId.HasValue)
            {
                _logger.Log(
                    LogLevel.Warning,
                    this,
                    LogFunction.Other,
                    "Webhook delivery claim did not include a lease {WebhookDeliveryId}",
                    delivery.WebhookDeliveryId);
                return;
            }

            var leaseId = delivery.LeaseId.Value;
            var attemptNumber = delivery.AttemptCount + 1;
            var startedUtc = _timeProvider.GetUtcNow().UtcDateTime;
            var webhookEvent = await _events.GetEventAsync(delivery.EventId, delivery.SiteId, cancellationToken);

            if (webhookEvent == null)
            {
                var missingResult = WebhookHttpResult.Failure(
                    null,
                    "Event not found for originating site.",
                    isPermanentFailure: true);

                await CompleteAttemptAsync(
                    delivery,
                    leaseId,
                    attemptNumber,
                    startedUtc,
                    startedUtc,
                    missingResult,
                    WebhookDeliveryStatus.Failed,
                    delivery.NextAttemptUtc,
                    cancellationToken);
                return;
            }

            var timeoutSeconds = await ResolveTimeoutSecondsAsync(delivery, cancellationToken);

            WebhookHttpResult result;
            try
            {
                result = await _transport.SendAsync(webhookEvent, delivery, timeoutSeconds, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                _logger.Log(
                    LogLevel.Error,
                    this,
                    LogFunction.Other,
                    exception,
                    "Webhook delivery transport failed {WebhookDeliveryId}",
                    delivery.WebhookDeliveryId);

                result = WebhookHttpResult.Failure(null, "Unexpected delivery transport error.");
            }

            var completedUtc = _timeProvider.GetUtcNow().UtcDateTime;
            var outcome = WebhookResponseClassifier.Classify(result);
            WebhookDeliveryStatus status;
            var nextAttemptUtc = delivery.NextAttemptUtc;

            switch (outcome)
            {
                case WebhookDeliveryOutcome.Succeeded:
                    status = WebhookDeliveryStatus.Succeeded;
                    break;

                case WebhookDeliveryOutcome.PermanentFailure:
                    status = WebhookDeliveryStatus.Failed;
                    break;

                default:
                    var decision = _retryPolicy.Evaluate(
                        delivery.AttemptCount,
                        delivery.EventId,
                        completedUtc,
                        result.RetryAfterUtc);

                    status = decision.ShouldRetry ? WebhookDeliveryStatus.RetryScheduled : WebhookDeliveryStatus.Failed;
                    if (decision.ShouldRetry)
                    {
                        nextAttemptUtc = decision.NextAttemptUtc;
                    }

                    break;
            }

            await CompleteAttemptAsync(
                delivery,
                leaseId,
                attemptNumber,
                startedUtc,
                completedUtc,
                result,
                status,
                nextAttemptUtc,
                cancellationToken);
        }

        private async Task CompleteAttemptAsync(
            WebhookDelivery delivery,
            Guid leaseId,
            int attemptNumber,
            DateTime startedUtc,
            DateTime completedUtc,
            WebhookHttpResult result,
            WebhookDeliveryStatus status,
            DateTime nextAttemptUtc,
            CancellationToken cancellationToken)
        {
            var completedUtcValue = status == WebhookDeliveryStatus.Succeeded ? completedUtc : (DateTime?)null;

            var updated = await _deliveries.CompleteDeliveryAsync(
                delivery.WebhookDeliveryId,
                leaseId,
                status,
                result.StatusCode,
                result.Error,
                completedUtc,
                completedUtcValue,
                nextAttemptUtc,
                cancellationToken);

            if (updated)
            {
                await RecordAttemptAsync(
                    delivery,
                    attemptNumber,
                    startedUtc,
                    completedUtc,
                    result,
                    status == WebhookDeliveryStatus.Succeeded,
                    cancellationToken);
            }

            LogCompletion(delivery, status, result.StatusCode, result.Error, attemptNumber, nextAttemptUtc, updated);
        }

        private async Task RecordAttemptAsync(
            WebhookDelivery delivery,
            int attemptNumber,
            DateTime startedUtc,
            DateTime completedUtc,
            WebhookHttpResult result,
            bool success,
            CancellationToken cancellationToken)
        {
            try
            {
                var duration = (int)Math.Clamp(
                    Math.Round((completedUtc - startedUtc).TotalMilliseconds),
                    0,
                    int.MaxValue);

                await _attempts.AddAttemptAsync(new WebhookDeliveryAttempt
                {
                    SiteId = delivery.SiteId,
                    WebhookDeliveryId = delivery.WebhookDeliveryId,
                    AttemptNumber = attemptNumber,
                    StartedUtc = startedUtc,
                    CompletedUtc = completedUtc,
                    DurationMilliseconds = duration,
                    HttpStatusCode = result.StatusCode,
                    Success = success,
                    Error = result.Error
                }, cancellationToken);
            }
            catch (Exception exception)
            {
                _logger.Log(
                    LogLevel.Error,
                    this,
                    LogFunction.Create,
                    exception,
                    "Webhook delivery attempt could not be recorded {WebhookDeliveryId} {AttemptNumber}",
                    delivery.WebhookDeliveryId,
                    attemptNumber);
            }
        }

        private async Task TryFailDeliveryAsync(
            WebhookDelivery delivery,
            string error,
            CancellationToken cancellationToken)
        {
            if (!delivery.LeaseId.HasValue)
            {
                return;
            }

            try
            {
                var now = _timeProvider.GetUtcNow().UtcDateTime;
                var attemptNumber = delivery.AttemptCount + 1;
                var result = WebhookHttpResult.Failure(null, error, isPermanentFailure: true);

                await CompleteAttemptAsync(
                    delivery,
                    delivery.LeaseId.Value,
                    attemptNumber,
                    now,
                    now,
                    result,
                    WebhookDeliveryStatus.Failed,
                    delivery.NextAttemptUtc,
                    cancellationToken);
            }
            catch (Exception exception)
            {
                _logger.Log(
                    LogLevel.Error,
                    this,
                    LogFunction.Other,
                    exception,
                    "Webhook delivery failure state could not be recorded {WebhookDeliveryId}",
                    delivery.WebhookDeliveryId);
            }
        }

        private async Task<int> ResolveTimeoutSecondsAsync(
            WebhookDelivery delivery,
            CancellationToken cancellationToken)
        {
            var defaultTimeout = Math.Clamp(_options.DefaultTimeoutSeconds, 1, _maxTimeoutSeconds);
            var subscription = await _subscriptions.GetSubscriptionAsync(
                delivery.WebhookSubscriptionId,
                delivery.SiteId,
                cancellationToken);

            if (subscription == null)
            {
                return defaultTimeout;
            }

            var endpoint = await _endpoints.GetEndpointAsync(
                subscription.WebhookEndpointId,
                delivery.SiteId,
                cancellationToken);

            if (endpoint == null || endpoint.TimeoutSeconds <= 0)
            {
                return defaultTimeout;
            }

            return Math.Clamp(endpoint.TimeoutSeconds, 1, _maxTimeoutSeconds);
        }

        private void LogCompletion(
            WebhookDelivery delivery,
            WebhookDeliveryStatus status,
            int? statusCode,
            string error,
            int attemptNumber,
            DateTime nextAttemptUtc,
            bool updated)
        {
            if (!updated)
            {
                _logger.Log(
                    LogLevel.Warning,
                    this,
                    LogFunction.Update,
                    "Webhook delivery lease was lost before completion {WebhookDeliveryId}",
                    delivery.WebhookDeliveryId);
                return;
            }

            if (status == WebhookDeliveryStatus.Succeeded)
            {
                _logger.Log(
                    LogLevel.Information,
                    this,
                    LogFunction.Update,
                    "Webhook delivery succeeded {WebhookDeliveryId} {StatusCode} {AttemptNumber}",
                    delivery.WebhookDeliveryId,
                    statusCode,
                    attemptNumber);
            }
            else if (status == WebhookDeliveryStatus.RetryScheduled)
            {
                _logger.Log(
                    LogLevel.Warning,
                    this,
                    LogFunction.Update,
                    "Webhook delivery retry scheduled {WebhookDeliveryId} {StatusCode} {AttemptNumber} {NextAttemptUtc}",
                    delivery.WebhookDeliveryId,
                    statusCode,
                    attemptNumber,
                    nextAttemptUtc);
            }
            else
            {
                _logger.Log(
                    LogLevel.Warning,
                    this,
                    LogFunction.Update,
                    "Webhook delivery failed {WebhookDeliveryId} {StatusCode} {Error}",
                    delivery.WebhookDeliveryId,
                    statusCode,
                    error);
            }
        }
    }
}
