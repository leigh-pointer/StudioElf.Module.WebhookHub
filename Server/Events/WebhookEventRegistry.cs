using System;
using System.Collections.Generic;
using System.Linq;
using StudioElf.WebhookHub.Abstractions;

namespace StudioElf.Module.WebhookHub.Events
{
    /// <summary>
    /// In-memory registry of event type metadata.
    /// </summary>
    /// <remarks>
    /// The registry holds configuration metadata only. It is not authoritative event
    /// storage. Registrations are applied during application startup and treated as
    /// read-only afterwards.
    /// </remarks>
    public class WebhookEventRegistry : IWebhookEventRegistry
    {
        private readonly object _sync = new();
        private readonly Dictionary<Type, WebhookEventRegistration> _registrationsByType = new();
        private readonly Dictionary<string, WebhookEventRegistration> _registrationsByEventType = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Initialises an empty registry.
        /// </summary>
        public WebhookEventRegistry()
        {
        }

        /// <summary>
        /// Initialises a registry from application startup descriptors.
        /// </summary>
        /// <param name="registrations">Event registration descriptors.</param>
        public WebhookEventRegistry(IEnumerable<WebhookEventRegistration> registrations)
        {
            if (registrations == null)
            {
                return;
            }

            foreach (var registration in registrations)
            {
                Register(registration);
            }
        }

        /// <inheritdoc />
        public void Register<TEvent>(string eventType, int schemaVersion = 1)
            where TEvent : class
        {
            Register(new WebhookEventRegistration(typeof(TEvent), eventType, schemaVersion));
        }

        /// <inheritdoc />
        public bool TryGetRegistration(Type eventClrType, out WebhookEventRegistration registration)
        {
            ArgumentNullException.ThrowIfNull(eventClrType);

            lock (_sync)
            {
                return _registrationsByType.TryGetValue(eventClrType, out registration);
            }
        }

        /// <inheritdoc />
        public bool TryGetRegistration(string eventType, out WebhookEventRegistration registration)
        {
            if (string.IsNullOrWhiteSpace(eventType))
            {
                registration = null;
                return false;
            }

            lock (_sync)
            {
                return _registrationsByEventType.TryGetValue(eventType, out registration);
            }
        }

        /// <inheritdoc />
        public IReadOnlyCollection<string> GetRegisteredEvents()
        {
            lock (_sync)
            {
                return _registrationsByEventType.Keys.ToList().AsReadOnly();
            }
        }

        /// <inheritdoc />
        public IReadOnlyCollection<WebhookEventRegistration> GetRegistrations()
        {
            lock (_sync)
            {
                return _registrationsByEventType.Values.ToList().AsReadOnly();
            }
        }

        private void Register(WebhookEventRegistration registration)
        {
            ArgumentNullException.ThrowIfNull(registration);

            lock (_sync)
            {
                if (_registrationsByType.ContainsKey(registration.EventClrType))
                {
                    throw new InvalidOperationException(
                        $"The event payload type '{registration.EventClrType.FullName}' is already registered.");
                }

                if (_registrationsByEventType.ContainsKey(registration.EventType))
                {
                    throw new InvalidOperationException(
                        $"The event type '{registration.EventType}' is already registered.");
                }

                _registrationsByType.Add(registration.EventClrType, registration);
                _registrationsByEventType.Add(registration.EventType, registration);
            }
        }
    }
}
