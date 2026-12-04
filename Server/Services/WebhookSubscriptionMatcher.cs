using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using StudioElf.Module.WebhookHub.Enums;
using StudioElf.Module.WebhookHub.Events;
using StudioElf.Module.WebhookHub.Repository;

namespace StudioElf.Module.WebhookHub.Services
{
    /// <summary>
    /// Matches captured events to enabled site-scoped subscriptions.
    /// </summary>
    public class WebhookSubscriptionMatcher : IWebhookSubscriptionMatcher
    {
        private readonly IWebhookSubscriptionRepository _subscriptions;
        private readonly IWebhookEndpointRepository _endpoints;
        private readonly TimeProvider _timeProvider;

        public WebhookSubscriptionMatcher(
            IWebhookSubscriptionRepository subscriptions,
            IWebhookEndpointRepository endpoints,
            TimeProvider timeProvider)
        {
            _subscriptions = subscriptions;
            _endpoints = endpoints;
            _timeProvider = timeProvider;
        }

        public async Task<IReadOnlyCollection<Models.WebhookDelivery>> MatchAsync(
            WebhookEventEnvelope envelope,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(envelope);

            if (envelope.SiteId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(envelope), "A valid Oqtane site context is required.");
            }

            var deliveries = new List<Models.WebhookDelivery>();
            var nextAttemptUtc = _timeProvider.GetUtcNow().UtcDateTime;

            var subscriptions = await _subscriptions.GetEnabledSubscriptionsAsync(
                envelope.SiteId,
                envelope.EventType,
                cancellationToken);

            foreach (var subscription in subscriptions)
            {
                var endpoint = await _endpoints.GetEndpointAsync(
                    subscription.WebhookEndpointId,
                    envelope.SiteId,
                    cancellationToken);

                if (endpoint == null || !endpoint.IsEnabled)
                {
                    continue;
                }

                deliveries.Add(new Models.WebhookDelivery
                {
                    SiteId = envelope.SiteId,
                    EventId = envelope.EventId,
                    WebhookSubscriptionId = subscription.WebhookSubscriptionId,
                    DestinationUrl = endpoint.Url,
                    Status = WebhookDeliveryStatus.Pending,
                    AttemptCount = 0,
                    NextAttemptUtc = nextAttemptUtc
                });
            }

            return deliveries;
        }
    }
}
