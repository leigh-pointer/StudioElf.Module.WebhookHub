namespace StudioElf.WebhookHub.EventReceiver
{
    /// <summary>
    /// In-memory execution history for the demonstration receiver. Not durable; restarting
    /// the receiver clears history and idempotency state.
    /// </summary>
    public sealed class WebhookExecutionStore
    {
        private readonly object _sync = new();
        private readonly List<WebhookExecutionRecord> _records = new();
        private readonly int _maxRecords;
        private long _nextId;
        private long _totalReceived;
        private int _duplicateRequests;

        public WebhookExecutionStore(ReceiverOptions options)
        {
            _maxRecords = Math.Max(10, options.MaxRecords);
        }

        public void RecordReceived()
        {
            lock (_sync)
            {
                _totalReceived++;
            }
        }

        public void RecordDuplicate()
        {
            lock (_sync)
            {
                _duplicateRequests++;
            }
        }

        public long AddRecord(
            DateTimeOffset receivedUtc,
            Guid? eventId,
            string? eventType,
            int? tenantId,
            int? siteId,
            string? entityName,
            int? entityId,
            string? action,
            DateTime? occurredUtc,
            string verification,
            string execution,
            int httpStatusCode,
            string message)
        {
            lock (_sync)
            {
                var record = new WebhookExecutionRecord
                {
                    Id = ++_nextId,
                    ReceivedUtc = receivedUtc,
                    EventId = eventId,
                    EventType = eventType,
                    TenantId = tenantId,
                    SiteId = siteId,
                    EntityName = entityName,
                    EntityId = entityId,
                    Action = action,
                    OccurredUtc = occurredUtc,
                    Verification = verification,
                    Execution = execution,
                    HttpStatusCode = httpStatusCode,
                    Message = message
                };

                _records.Add(record);
                while (_records.Count > _maxRecords)
                {
                    _records.RemoveAt(0);
                }

                return record.Id;
            }
        }

        public ReceiverMetrics GetMetrics()
        {
            lock (_sync)
            {
                return new ReceiverMetrics
                {
                    TotalReceived = _totalReceived,
                    SuccessfulExecutions = _records.Count(item => item.Execution == "Accepted"),
                    RejectedRequests = _records.Count(item => item.Execution == "Rejected"),
                    DuplicateRequests = _duplicateRequests
                };
            }
        }

        public IReadOnlyList<WebhookExecutionRecord> GetRecent(int take)
        {
            lock (_sync)
            {
                return _records
                    .OrderByDescending(item => item.Id)
                    .Take(Math.Max(0, take))
                    .ToList();
            }
        }

        public WebhookExecutionRecord? GetById(long id)
        {
            lock (_sync)
            {
                return _records.FirstOrDefault(item => item.Id == id);
            }
        }
    }
}
