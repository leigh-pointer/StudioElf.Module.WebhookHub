using System;
using System.Security.Cryptography;

namespace StudioElf.Module.WebhookHub.Security
{
    /// <summary>
    /// Generates cryptographically secure endpoint signing secrets with 256 bits of entropy.
    /// </summary>
    public static class WebhookSecretGenerator
    {
        public const int SecretBytes = 32;

        public static string Generate()
        {
            var bytes = RandomNumberGenerator.GetBytes(SecretBytes);
            return Convert.ToHexString(bytes).ToLowerInvariant();
        }
    }
}
