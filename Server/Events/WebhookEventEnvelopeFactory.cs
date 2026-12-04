using System;
using System.Text.Json;
using StudioElf.WebhookHub.Abstractions;

namespace StudioElf.Module.WebhookHub.Events
{
    /// <summary>
    /// Creates standard Webhook Hub event envelopes.
    /// </summary>
    public sealed class WebhookEventEnvelopeFactory
    {
        private static readonly JsonSerializerOptions _serializerOptions = new(JsonSerializerDefaults.Web);
        private readonly TimeProvider _timeProvider;

        /// <summary>
        /// Initialises a new envelope factory.
        /// </summary>
        /// <param name="timeProvider">Provides the UTC clock used for occurrence timestamps.</param>
        public WebhookEventEnvelopeFactory(TimeProvider timeProvider)
        {
            ArgumentNullException.ThrowIfNull(timeProvider);
            _timeProvider = timeProvider;
        }

        /// <summary>
        /// Creates an envelope and serialises the event payload.
        /// </summary>
        /// <typeparam name="TEvent">The event payload type.</typeparam>
        /// <param name="eventData">The event payload.</param>
        /// <param name="registration">The registration describing the event type.</param>
        /// <param name="siteId">The originating Oqtane site.</param>
        /// <param name="moduleId">The originating Oqtane module, where applicable.</param>
        /// <returns>The populated event envelope.</returns>
        public WebhookEventEnvelope Create<TEvent>(
            TEvent eventData,
            WebhookEventRegistration registration,
            int siteId,
            int? moduleId = null)
            where TEvent : class
        {
            ArgumentNullException.ThrowIfNull(eventData);
            ArgumentNullException.ThrowIfNull(registration);

            if (registration.EventClrType != typeof(TEvent))
            {
                throw new ArgumentException(
                    $"The registration describes '{registration.EventClrType.FullName}' but the published event is '{typeof(TEvent).FullName}'.",
                    nameof(registration));
            }

            if (siteId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(siteId), "A valid Oqtane site context is required.");
            }

            return new WebhookEventEnvelope
            {
                EventId = Guid.NewGuid(),
                EventType = registration.EventType,
                OccurredUtc = _timeProvider.GetUtcNow().UtcDateTime,
                SiteId = siteId,
                ModuleId = moduleId,
                SchemaVersion = registration.SchemaVersion,
                Payload = JsonSerializer.Serialize(eventData, _serializerOptions)
            };
        }
    }
}
