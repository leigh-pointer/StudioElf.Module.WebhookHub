using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;

namespace StudioElf.Module.WebhookHubExamples.Receiver
{
    /// <summary>
    /// Records processed EventId values for idempotent webhook processing.
    /// </summary>
    /// <remarks>
    /// Production receivers should use durable storage shared by all receiver instances.
    /// </remarks>
    public interface IWebhookIdempotencyStore
    {
        /// <summary>
        /// Records an EventId. Returns true when recorded for the first time; false when
        /// the EventId was already recorded.
        /// </summary>
        Task<bool> TryRecordAsync(string eventId, DateTimeOffset recordedUtc, CancellationToken cancellationToken = default);
    }

    /// <summary>
    /// In-memory idempotency store for illustrative examples and tests only. Not durable.
    /// </summary>
    public sealed class InMemoryWebhookIdempotencyStore : IWebhookIdempotencyStore
    {
        private readonly ConcurrentDictionary<string, DateTimeOffset> _processed = new(StringComparer.OrdinalIgnoreCase);

        public Task<bool> TryRecordAsync(
            string eventId,
            DateTimeOffset recordedUtc,
            CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(eventId);
            cancellationToken.ThrowIfCancellationRequested();

            return Task.FromResult(_processed.TryAdd(eventId, recordedUtc));
        }
    }
}
