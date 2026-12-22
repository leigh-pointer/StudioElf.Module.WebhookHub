using System;
using System.Threading;
using StudioElf.WebhookHub.Abstractions;

namespace StudioElf.WebhookHub.Testing
{
    /// <summary>
    /// A single event recorded by <see cref="RecordingWebhookEventPublisher"/>.
    /// </summary>
    public sealed class PublishedWebhookEvent
    {
        /// <summary>
        /// The event payload CLR type.
        /// </summary>
        public Type EventClrType { get; init; } = typeof(object);

        /// <summary>
        /// The event payload object.
        /// </summary>
        public object Payload { get; init; } = new object();

        /// <summary>
        /// The cancellation token supplied to the publish call.
        /// </summary>
        public CancellationToken CancellationToken { get; init; }

        /// <summary>
        /// The module identifier supplied through <see cref="WebhookEventPublishContext"/>,
        /// when the context overload was used.
        /// </summary>
        public int? ModuleId { get; init; }
    }
}
