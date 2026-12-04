using System;
using System.Threading;
using System.Threading.Tasks;
using Oqtane.Enums;
using Oqtane.Infrastructure;
using Oqtane.Shared;
using StudioElf.Module.WebhookHub.Events;
using StudioElf.Module.WebhookHub.Repository;
using StudioElf.WebhookHub.Abstractions;

namespace StudioElf.Module.WebhookHub.Services
{
    /// <summary>
    /// Hub-side implementation of the event publishing contract.
    /// </summary>
    /// <remarks>
    /// Event capture validates the registered event type, associates the ambient Oqtane
    /// site, serialises the payload and persists the event. It never performs external
    /// HTTP delivery.
    /// </remarks>
    public class WebhookEventCaptureService : IWebhookEventPublisher
    {
        private readonly IWebhookEventRegistry _registry;
        private readonly IWebhookEventRepository _repository;
        private readonly IWebhookSubscriptionMatcher _matcher;
        private readonly WebhookEventEnvelopeFactory _envelopeFactory;
        private readonly ITenantManager _tenantManager;
        private readonly ILogManager _logger;

        public WebhookEventCaptureService(
            IWebhookEventRegistry registry,
            IWebhookEventRepository repository,
            IWebhookSubscriptionMatcher matcher,
            WebhookEventEnvelopeFactory envelopeFactory,
            ITenantManager tenantManager,
            ILogManager logger)
        {
            _registry = registry;
            _repository = repository;
            _matcher = matcher;
            _envelopeFactory = envelopeFactory;
            _tenantManager = tenantManager;
            _logger = logger;
        }

        /// <inheritdoc />
        public Task PublishAsync<TEvent>(
            TEvent eventData,
            CancellationToken cancellationToken = default)
            where TEvent : class
        {
            return PublishAsync(eventData, new WebhookEventPublishContext(), cancellationToken);
        }

        /// <inheritdoc />
        public async Task PublishAsync<TEvent>(
            TEvent eventData,
            WebhookEventPublishContext context,
            CancellationToken cancellationToken = default)
            where TEvent : class
        {
            cancellationToken.ThrowIfCancellationRequested();

            ArgumentNullException.ThrowIfNull(eventData);
            ArgumentNullException.ThrowIfNull(context);

            if (!_registry.TryGetRegistration(typeof(TEvent), out var registration))
            {
                _logger.Log(
                    LogLevel.Error,
                    this,
                    LogFunction.Create,
                    "Webhook Hub event type was not registered {EventClrType}",
                    typeof(TEvent).FullName);

                throw new InvalidOperationException(
                    $"The event type '{typeof(TEvent).FullName}' is not registered with Webhook Hub.");
            }

            var siteId = ResolveSiteId(registration.EventType);

            cancellationToken.ThrowIfCancellationRequested();

            var envelope = _envelopeFactory.Create(eventData, registration, siteId, context.ModuleId);
            var deliveries = await _matcher.MatchAsync(envelope, cancellationToken);

            await _repository.AddEventWithDeliveriesAsync(new Models.WebhookEvent
            {
                EventId = envelope.EventId,
                EventType = envelope.EventType,
                OccurredUtc = envelope.OccurredUtc,
                SiteId = envelope.SiteId,
                ModuleId = envelope.ModuleId,
                SchemaVersion = envelope.SchemaVersion,
                Payload = envelope.Payload
            }, deliveries, cancellationToken);

            _logger.Log(
                LogLevel.Information,
                this,
                LogFunction.Create,
                "Webhook Hub event captured {EventId} {EventType} {SiteId} {DeliveryCount}",
                envelope.EventId,
                envelope.EventType,
                envelope.SiteId,
                deliveries.Count);
        }

        private int ResolveSiteId(string eventType)
        {
            var alias = _tenantManager.GetAlias();
            if (alias == null || alias.SiteId <= 0)
            {
                _logger.Log(
                    LogLevel.Error,
                    this,
                    LogFunction.Create,
                    "Webhook Hub could not determine the originating site for event type {EventType}",
                    eventType);

                throw new InvalidOperationException(
                    "A valid Oqtane site context is required to publish a Webhook Hub event.");
            }

            return alias.SiteId;
        }
    }
}
