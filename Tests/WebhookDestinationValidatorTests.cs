using System;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using StudioElf.Module.WebhookHub.Delivery;

namespace StudioElf.Module.WebhookHub.Tests;

public class WebhookDestinationValidatorTests
{
    [Theory]
    [InlineData("93.184.216.34")]
    [InlineData("8.8.8.8")]
    [InlineData("1.1.1.1")]
    [InlineData("2606:4700:4700::1111")]
    [InlineData("2001:4860:4860::8888")]
    public void IsProhibited_PublicAddressesAreAllowed(string address)
    {
        var validator = new WebhookDestinationValidator();

        Assert.False(validator.IsProhibited(IPAddress.Parse(address)));
    }

    [Theory]
    [InlineData("0.0.0.0")]
    [InlineData("10.0.0.1")]
    [InlineData("100.64.0.1")]
    [InlineData("127.0.0.1")]
    [InlineData("169.254.1.1")]
    [InlineData("172.16.0.1")]
    [InlineData("192.0.0.1")]
    [InlineData("192.0.2.1")]
    [InlineData("192.168.1.1")]
    [InlineData("198.18.0.1")]
    [InlineData("198.51.100.1")]
    [InlineData("203.0.113.1")]
    [InlineData("224.0.0.1")]
    [InlineData("240.0.0.1")]
    [InlineData("255.255.255.255")]
    [InlineData("::")]
    [InlineData("::1")]
    [InlineData("fc00::1")]
    [InlineData("fd12::1")]
    [InlineData("fe80::1")]
    [InlineData("fec0::1")]
    [InlineData("ff02::1")]
    [InlineData("2001:db8::1")]
    [InlineData("64:ff9b::1")]
    [InlineData("::ffff:127.0.0.1")]
    [InlineData("::ffff:10.0.0.1")]
    public void IsProhibited_NonPublicAddressesAreRejected(string address)
    {
        var validator = new WebhookDestinationValidator();

        Assert.True(validator.IsProhibited(IPAddress.Parse(address)));
    }

    [Fact]
    public async Task ValidateAsync_HttpsPublicHost_Passes()
    {
        var validator = CreateValidator("93.184.216.34");

        await validator.ValidateAsync(new Uri("https://example.com/hook"));
    }

    [Fact]
    public async Task ValidateAsync_RejectsHttp()
    {
        var validator = CreateValidator("93.184.216.34");

        await Assert.ThrowsAsync<WebhookDestinationException>(
            () => validator.ValidateAsync(new Uri("http://example.com/hook")));
    }

    [Theory]
    [InlineData("https://localhost/hook")]
    [InlineData("https://sub.localhost/hook")]
    public async Task ValidateAsync_RejectsLocalhost(string url)
    {
        var validator = CreateValidator("127.0.0.1");

        await Assert.ThrowsAsync<WebhookDestinationException>(
            () => validator.ValidateAsync(new Uri(url)));
    }

    [Fact]
    public async Task ValidateAsync_RejectsWhenAnyResolvedAddressIsProhibited()
    {
        var validator = new WebhookDestinationValidator((host, cancellationToken) =>
            Task.FromResult(new[] { IPAddress.Parse("93.184.216.34"), IPAddress.Parse("10.0.0.5") }));

        await Assert.ThrowsAsync<WebhookDestinationException>(
            () => validator.ValidateAsync(new Uri("https://example.com/hook")));
    }

    [Fact]
    public async Task ValidateAsync_RejectsUnresolvableHost()
    {
        var validator = new WebhookDestinationValidator((host, cancellationToken) =>
            Task.FromException<IPAddress[]>(new InvalidOperationException("dns failure")));

        await Assert.ThrowsAsync<WebhookDestinationException>(
            () => validator.ValidateAsync(new Uri("https://example.com/hook")));
    }

    [Fact]
    public async Task ValidateAsync_AcceptsPublicIpLiteral()
    {
        var validator = new WebhookDestinationValidator();

        await validator.ValidateAsync(new Uri("https://93.184.216.34/hook"));
    }

    [Fact]
    public async Task ValidateAsync_RejectsPrivateIpLiteral()
    {
        var validator = new WebhookDestinationValidator();

        await Assert.ThrowsAsync<WebhookDestinationException>(
            () => validator.ValidateAsync(new Uri("https://10.0.0.1/hook")));
    }

    [Fact]
    public async Task ValidateAsync_RejectsUrlCredentials()
    {
        var validator = new WebhookDestinationValidator();

        await Assert.ThrowsAsync<WebhookDestinationException>(
            () => validator.ValidateAsync(new Uri("https://user:secret@example.com/hook")));
    }

    [Fact]
    public void ValidatePolicy_AcceptsHttpsHostWithoutDnsResolution()
    {
        var validator = new WebhookDestinationValidator((host, token) =>
            Task.FromException<IPAddress[]>(new InvalidOperationException("DNS must not be called")));

        validator.ValidatePolicy("https://unresolvable.example.invalid/hook");
    }

    [Fact]
    public void ValidatePolicy_RejectsDisallowedPort()
    {
        var validator = new WebhookDestinationValidator();

        Assert.Throws<WebhookDestinationException>(
            () => validator.ValidatePolicy("https://example.com:8443/hook"));
    }

    [Fact]
    public void ValidatePolicy_AllowsExplicitlyConfiguredPort()
    {
        var validator = new WebhookDestinationValidator(
            null,
            new WebhookDestinationPolicy(new[] { 443, 8443 }));

        validator.ValidatePolicy("https://example.com:8443/hook");
    }

    [Theory]
    [InlineData("http://example.com/hook")]
    [InlineData("ftp://example.com/hook")]
    [InlineData("https://localhost./hook")]
    [InlineData("https://user:secret@example.com/hook")]
    [InlineData("https://10.0.0.1/hook")]
    [InlineData("https://[::1]/hook")]
    [InlineData("not-a-url")]
    public void ValidatePolicy_RejectsUnsafeDestinationsWithoutDns(string url)
    {
        var validator = new WebhookDestinationValidator((host, token) =>
            Task.FromException<IPAddress[]>(new InvalidOperationException("DNS must not be called")));

        Assert.Throws<WebhookDestinationException>(() => validator.ValidatePolicy(url));
    }

    [Fact]
    public void ValidatePolicy_CanExplicitlyAllowHttpWithPortConfigured()
    {
        var validator = new WebhookDestinationValidator(
            null,
            new WebhookDestinationPolicy(new[] { 443, 80 }, requireHttps: false));

        validator.ValidatePolicy("http://example.com/hook");
    }

    [Fact]
    public void CreateHandler_DisablesRedirectsAndUsesConnectValidation()
    {
        var handler = WebhookHttpClient.CreateHandler(new FakeDestinationValidator());

        Assert.False(handler.AllowAutoRedirect);
        Assert.False(handler.UseCookies);
        Assert.False(handler.UseProxy);
        Assert.NotNull(handler.ConnectCallback);
    }

    private static WebhookDestinationValidator CreateValidator(string resolvedAddress)
    {
        return new WebhookDestinationValidator((host, cancellationToken) =>
            Task.FromResult(new[] { IPAddress.Parse(resolvedAddress) }));
    }
}
