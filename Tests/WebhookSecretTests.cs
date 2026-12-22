using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using StudioElf.Module.WebhookHub.Models;
using StudioElf.Module.WebhookHub.Security;

namespace StudioElf.Module.WebhookHub.Tests;

public class WebhookSecretTests
{
    [Fact]
    public void Generate_ProducesIndependent256BitHexSecrets()
    {
        var first = WebhookSecretGenerator.Generate();
        var second = WebhookSecretGenerator.Generate();

        Assert.Equal(64, first.Length);
        Assert.Equal(64, second.Length);
        Assert.NotEqual(first, second);
        Assert.True(first.All(Uri.IsHexDigit));
        Assert.True(second.All(Uri.IsHexDigit));
    }

    [Fact]
    public void DataProtectionProtector_RoundTripsAndNeverStoresPlaintext()
    {
        var provider = new EphemeralDataProtectionProvider();
        var protector = new DataProtectionWebhookSecretProtector(provider);
        var secret = WebhookSecretGenerator.Generate();

        var stored = protector.Protect(secret);

        Assert.NotEqual(secret, stored);
        Assert.DoesNotContain(secret, stored);
        Assert.Equal(secret, protector.Unprotect(stored));
    }

    [Fact]
    public void DataProtectionProtector_SharedKeyRingDecryptsAcrossInstances()
    {
        var sharedProvider = new EphemeralDataProtectionProvider();
        var firstInstance = new DataProtectionWebhookSecretProtector(sharedProvider);
        var secondInstance = new DataProtectionWebhookSecretProtector(sharedProvider);
        var secret = WebhookSecretGenerator.Generate();

        var stored = firstInstance.Protect(secret);

        Assert.Equal(secret, secondInstance.Unprotect(stored));
    }

    [Fact]
    public void DataProtectionProtector_LostKeyRingCannotDecrypt()
    {
        var original = new DataProtectionWebhookSecretProtector(new EphemeralDataProtectionProvider());
        var stored = original.Protect(WebhookSecretGenerator.Generate());
        var replacement = new DataProtectionWebhookSecretProtector(new EphemeralDataProtectionProvider());

        Assert.ThrowsAny<CryptographicException>(() => replacement.Unprotect(stored));
    }

    [Fact]
    public void EndpointSerialization_DoesNotExposeProtectedSecret()
    {
        var endpoint = new WebhookEndpoint
        {
            WebhookEndpointId = 1,
            SiteId = 1,
            Name = "CRM",
            Url = "https://example.com/hook",
            ProtectedSecret = FakeSecretProtector.Prefix + "top-secret-value"
        };

        var json = JsonSerializer.Serialize(endpoint, new JsonSerializerOptions(JsonSerializerDefaults.Web));

        Assert.DoesNotContain("top-secret-value", json);
        Assert.DoesNotContain("protectedSecret", json, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("\"hasSecret\":true", json);
    }

    [Fact]
    public void EndpointSerialization_ReportsMissingSecret()
    {
        var endpoint = new WebhookEndpoint
        {
            WebhookEndpointId = 1,
            SiteId = 1,
            Name = "CRM",
            Url = "https://example.com/hook"
        };

        var json = JsonSerializer.Serialize(endpoint, new JsonSerializerOptions(JsonSerializerDefaults.Web));

        Assert.Contains("\"hasSecret\":false", json);
    }
}
