namespace StudioElf.Module.WebhookHub.Security
{
    /// <summary>
    /// Protects and unprotects endpoint signing secrets at rest.
    /// </summary>
    public interface IWebhookSecretProtector
    {
        /// <summary>
        /// Protects a plaintext secret for storage.
        /// </summary>
        string Protect(string secret);

        /// <summary>
        /// Unprotects a stored secret. Throws when the key ring cannot decrypt it.
        /// </summary>
        string Unprotect(string protectedSecret);
    }
}
