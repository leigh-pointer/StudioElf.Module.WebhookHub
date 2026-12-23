namespace StudioElf.WebhookHub.EventReceiver
{
    public sealed class WebhookExecutionRecord
    {
        public long Id { get; init; }

        public DateTimeOffset ReceivedUtc { get; init; }

        public Guid? EventId { get; init; }

        public string? EventType { get; init; }

        public int? TenantId { get; init; }

        public int? SiteId { get; init; }

        public string? EntityName { get; init; }

        public int? EntityId { get; init; }

        public string? Action { get; init; }

        public DateTime? OccurredUtc { get; init; }

        public string Verification { get; init; } = string.Empty;

        public string Execution { get; init; } = string.Empty;

        public int HttpStatusCode { get; init; }

        public string Message { get; init; } = string.Empty;
    }

    public sealed class ReceiverMetrics
    {
        public long TotalReceived { get; init; }

        public int SuccessfulExecutions { get; init; }

        public int RejectedRequests { get; init; }

        public int DuplicateRequests { get; init; }
    }
}
