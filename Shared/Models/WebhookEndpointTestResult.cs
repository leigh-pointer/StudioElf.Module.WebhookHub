namespace StudioElf.Module.WebhookHub.Models
{
    /// <summary>
    /// Sanitised result of an administrative endpoint test request.
    /// </summary>
    public sealed class WebhookEndpointTestResult
    {
        public bool Succeeded { get; set; }

        public int? StatusCode { get; set; }

        public string FailureCategory { get; set; }

        public string Message { get; set; }
    }
}
