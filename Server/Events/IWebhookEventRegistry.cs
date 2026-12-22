using System;
using System.Collections.Generic;
using StudioElf.WebhookHub.Abstractions;

namespace StudioElf.Module.WebhookHub.Events
{
    /// <summary>
    /// Identifies the event types understood by Webhook Hub.
    /// </summary>
    public interface IWebhookEventRegistry
    {
        /// <summary>
        /// Registers an event payload type under a stable event type name.
        /// </summary>
        /// <typeparam name="TEvent">The event payload type.</typeparam>
        /// <param name="eventType">The stable event type name.</param>
        /// <param name="schemaVersion">The payload schema version.</param>
        /// <exception cref="InvalidOperationException">
        /// The event payload type or event type name is already registered.
        /// </exception>
        void Register<TEvent>(string eventType, int schemaVersion = 1)
            where TEvent : class;

        /// <summary>
        /// Attempts to find the registration for an event payload type.
        /// </summary>
        /// <param name="eventClrType">The event payload CLR type.</param>
        /// <param name="registration">The matching registration, when found.</param>
        /// <returns><c>true</c> when the event type is registered.</returns>
        bool TryGetRegistration(Type eventClrType, out WebhookEventRegistration registration);

        /// <summary>
        /// Attempts to find the registration for a stable event type name.
        /// </summary>
        /// <param name="eventType">The event type name.</param>
        /// <param name="registration">The matching registration, when found.</param>
        /// <returns><c>true</c> when the event type is registered.</returns>
        bool TryGetRegistration(string eventType, out WebhookEventRegistration registration);

        /// <summary>
        /// Gets the registered event type names.
        /// </summary>
        IReadOnlyCollection<string> GetRegisteredEvents();

        /// <summary>
        /// Gets a snapshot of all event registration descriptors, including optional metadata.
        /// </summary>
        IReadOnlyCollection<WebhookEventRegistration> GetRegistrations();
    }
}
