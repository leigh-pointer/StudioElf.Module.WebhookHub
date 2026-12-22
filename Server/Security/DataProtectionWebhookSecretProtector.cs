using System;
using Microsoft.AspNetCore.DataProtection;

namespace StudioElf.Module.WebhookHub.Security
{
    /// <summary>
    /// ASP.NET Core Data Protection implementation for endpoint secrets.
    /// </summary>
    public sealed class DataProtectionWebhookSecretProtector : IWebhookSecretProtector
    {
        /// <summary>
        /// Fixed Data Protection purpose for endpoint secret protection.
        /// </summary>
        public const string Purpose = "StudioElf.WebhookHub.EndpointSecret.v1";

        private readonly IDataProtector _protector;

        public DataProtectionWebhookSecretProtector(IDataProtectionProvider provider)
        {
            ArgumentNullException.ThrowIfNull(provider);
            _protector = provider.CreateProtector(Purpose);
        }

        public string Protect(string secret)
        {
            if (string.IsNullOrWhiteSpace(secret))
            {
                throw new ArgumentException("A secret is required.", nameof(secret));
            }

            return _protector.Protect(secret);
        }

        public string Unprotect(string protectedSecret)
        {
            if (string.IsNullOrWhiteSpace(protectedSecret))
            {
                throw new ArgumentException("A protected secret is required.", nameof(protectedSecret));
            }

            return _protector.Unprotect(protectedSecret);
        }
    }
}
