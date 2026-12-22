using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using StudioElf.WebhookHub.Abstractions;

namespace StudioElf.WebhookHub.Testing
{
    /// <summary>
    /// Test implementation of <see cref="IWebhookEventPublisher"/> that records
    /// published events for assertions.
    /// </summary>
    /// <remarks>
    /// This test double performs no persistence and no delivery. It does not represent a
    /// production publishing implementation.
    /// </remarks>
    public sealed class RecordingWebhookEventPublisher : IWebhookEventPublisher
    {
        private readonly object _sync = new();
        private readonly List<PublishedWebhookEvent> _published = new();
        private readonly Queue<Exception> _failures = new();

        /// <summary>
        /// Snapshot of all recorded events in publish order.
        /// </summary>
        public IReadOnlyList<PublishedWebhookEvent> PublishedEvents
        {
            get
            {
                lock (_sync)
                {
                    return _published.ToList();
                }
            }
        }

        /// <summary>
        /// Number of recorded events.
        /// </summary>
        public int Count
        {
            get
            {
                lock (_sync)
                {
                    return _published.Count;
                }
            }
        }

        /// <summary>
        /// Optional exception thrown by the next publish call only. The call is not recorded.
        /// </summary>
        public Exception? NextFailure { get; set; }

        /// <summary>
        /// Queues an exception to be thrown by the next publish call. Multiple failures are
        /// thrown in order.
        /// </summary>
        public void QueueFailure(Exception exception)
        {
            ArgumentNullException.ThrowIfNull(exception);

            lock (_sync)
            {
                _failures.Enqueue(exception);
            }
        }

        /// <summary>
        /// Removes all recorded events and queued failures.
        /// </summary>
        public void Clear()
        {
            lock (_sync)
            {
                _published.Clear();
                _failures.Clear();
                NextFailure = null;
            }
        }

        /// <summary>
        /// Returns recorded events of the specified payload type in publish order.
        /// </summary>
        public IReadOnlyList<TEvent> GetEvents<TEvent>()
            where TEvent : class
        {
            return PublishedEvents
                .Where(item => item.EventClrType == typeof(TEvent))
                .Select(item => (TEvent)item.Payload)
                .ToList();
        }

        /// <summary>
        /// Returns the most recently recorded event of the specified payload type, or null.
        /// </summary>
        public TEvent? GetLast<TEvent>()
            where TEvent : class
        {
            return GetEvents<TEvent>().LastOrDefault();
        }

        /// <inheritdoc />
        public Task PublishAsync<TEvent>(
            TEvent eventData,
            CancellationToken cancellationToken = default)
            where TEvent : class
        {
            return PublishCore(eventData, null, cancellationToken);
        }

        /// <inheritdoc />
        public Task PublishAsync<TEvent>(
            TEvent eventData,
            WebhookEventPublishContext context,
            CancellationToken cancellationToken = default)
            where TEvent : class
        {
            ArgumentNullException.ThrowIfNull(context);
            return PublishCore(eventData, context, cancellationToken);
        }

        private Task PublishCore<TEvent>(
            TEvent eventData,
            WebhookEventPublishContext? context,
            CancellationToken cancellationToken)
            where TEvent : class
        {
            cancellationToken.ThrowIfCancellationRequested();
            ArgumentNullException.ThrowIfNull(eventData);

            lock (_sync)
            {
                if (_failures.Count > 0)
                {
                    throw _failures.Dequeue();
                }

                if (NextFailure != null)
                {
                    var failure = NextFailure;
                    NextFailure = null;
                    throw failure;
                }

                _published.Add(new PublishedWebhookEvent
                {
                    EventClrType = typeof(TEvent),
                    Payload = eventData,
                    CancellationToken = cancellationToken,
                    ModuleId = context?.ModuleId
                });
            }

            return Task.CompletedTask;
        }
    }
}
