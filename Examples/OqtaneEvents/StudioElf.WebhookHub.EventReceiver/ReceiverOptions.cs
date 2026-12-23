namespace StudioElf.WebhookHub.EventReceiver
{
    public sealed class ReceiverOptions
    {
        public const string SectionName = "WebhookReceiver";

        public string Secret { get; set; } = string.Empty;

        public int TimestampToleranceSeconds { get; set; } = 300;

        public int MaxRecords { get; set; } = 500;
    }
}
