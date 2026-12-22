using System;
using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using StudioElf.Module.WebhookHub.Delivery;
using StudioElf.Module.WebhookHub.Models;

namespace StudioElf.Module.WebhookHub.Tests;

public class WebhookSignatureTests
{
    private static readonly DateTimeOffset _now = new(2026, 12, 22, 12, 0, 0, TimeSpan.Zero);
    private static readonly long _timestamp = _now.ToUnixTimeSeconds();

    [Fact]
    public async Task SendAsync_SignsExactTransmittedBodyBytesWithTimestampHeaders()
    {
        var handler = RecordingHttpMessageHandler.Respond(HttpStatusCode.OK);
        var transport = new WebhookHttpTransport(
            new FakeHttpClientFactory { Handler = handler },
            new FakeDestinationValidator(),
            new FixedTimeProvider(_now));
        var webhookEvent = CreateEvent();
        var delivery = CreateDelivery();

        var result = await transport.SendAsync(webhookEvent, delivery, 30, TestSigningSecret.Secret);

        Assert.True(result.Succeeded);
        var request = Assert.Single(handler.Requests);

        Assert.Equal(webhookEvent.EventId.ToString(), request.Headers[WebhookSignature.EventIdHeader]);
        Assert.Equal(webhookEvent.EventId.ToString(), request.Headers[WebhookSignature.LegacyEventIdHeader]);
        Assert.Equal(_timestamp.ToString(CultureInfo.InvariantCulture), request.Headers[WebhookSignature.TimestampHeader]);
        Assert.StartsWith(WebhookSignature.SignaturePrefix, request.Headers[WebhookSignature.SignatureHeader]);

        var bodyBytes = Encoding.UTF8.GetBytes(request.Body);
        Assert.True(VerifySignature(
            bodyBytes,
            TestSigningSecret.Secret,
            request.Headers[WebhookSignature.TimestampHeader],
            request.Headers[WebhookSignature.SignatureHeader]));
    }

    [Fact]
    public async Task SendAsync_SignatureFailsVerificationWhenBodyIsModified()
    {
        var handler = RecordingHttpMessageHandler.Respond(HttpStatusCode.OK);
        var transport = new WebhookHttpTransport(
            new FakeHttpClientFactory { Handler = handler },
            new FakeDestinationValidator(),
            new FixedTimeProvider(_now));

        await transport.SendAsync(CreateEvent(), CreateDelivery(), 30, TestSigningSecret.Secret);

        var request = Assert.Single(handler.Requests);
        var tampered = Encoding.UTF8.GetBytes(request.Body + " ");
        Assert.False(VerifySignature(
            tampered,
            TestSigningSecret.Secret,
            request.Headers[WebhookSignature.TimestampHeader],
            request.Headers[WebhookSignature.SignatureHeader]));
    }

    [Fact]
    public async Task SendAsync_SignatureFailsVerificationWithDifferentSecret()
    {
        var handler = RecordingHttpMessageHandler.Respond(HttpStatusCode.OK);
        var transport = new WebhookHttpTransport(
            new FakeHttpClientFactory { Handler = handler },
            new FakeDestinationValidator(),
            new FixedTimeProvider(_now));

        await transport.SendAsync(CreateEvent(), CreateDelivery(), 30, TestSigningSecret.Secret);

        var request = Assert.Single(handler.Requests);
        Assert.False(VerifySignature(
            Encoding.UTF8.GetBytes(request.Body),
            "another-endpoint-secret",
            request.Headers[WebhookSignature.TimestampHeader],
            request.Headers[WebhookSignature.SignatureHeader]));
    }

    [Fact]
    public async Task SendAsync_DifferentSecretsProduceDifferentSignatures()
    {
        var handler = RecordingHttpMessageHandler.Respond(HttpStatusCode.OK);
        var transport = new WebhookHttpTransport(
            new FakeHttpClientFactory { Handler = handler },
            new FakeDestinationValidator(),
            new FixedTimeProvider(_now));

        await transport.SendAsync(CreateEvent(), CreateDelivery(), 30, "secret-one");
        await transport.SendAsync(CreateEvent(), CreateDelivery(), 30, "secret-two");

        Assert.NotEqual(
            handler.Requests[0].Headers[WebhookSignature.SignatureHeader],
            handler.Requests[1].Headers[WebhookSignature.SignatureHeader]);
    }

    [Fact]
    public async Task SendAsync_MissingSecretFailsWithoutRequest()
    {
        var handler = RecordingHttpMessageHandler.Respond(HttpStatusCode.OK);
        var transport = new WebhookHttpTransport(
            new FakeHttpClientFactory { Handler = handler },
            new FakeDestinationValidator(),
            new FixedTimeProvider(_now));

        var result = await transport.SendAsync(CreateEvent(), CreateDelivery(), 30, string.Empty);

        Assert.False(result.Succeeded);
        Assert.True(result.IsPermanentFailure);
        Assert.Equal("Endpoint secret is not configured.", result.Error);
        Assert.Equal(WebhookFailureCategories.Configuration, result.FailureCategory);
        Assert.Empty(handler.Requests);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("sha1=abc")]
    [InlineData("sha256=not-hex")]
    [InlineData("sha256=")]
    public void VerifySignature_MalformedOrMissingSignatureFails(string? header)
    {
        Assert.False(VerifySignature(
            Encoding.UTF8.GetBytes("body"),
            TestSigningSecret.Secret,
            _timestamp.ToString(CultureInfo.InvariantCulture),
            header));
    }

    [Fact]
    public void VerifySignature_TimestampToleranceAcceptsFreshAndRejectsStale()
    {
        var body = Encoding.UTF8.GetBytes("{\"test\":true}");
        var timestamp = _now.ToUnixTimeSeconds();
        var signature = WebhookSignature.CreateSignatureHeader(body, TestSigningSecret.Secret, timestamp);
        var tolerance = WebhookSignature.DefaultTimestampTolerance;

        Assert.True(VerifySignature(body, TestSigningSecret.Secret, timestamp.ToString(CultureInfo.InvariantCulture), signature, _now.AddMinutes(4)));
        Assert.False(VerifySignature(body, TestSigningSecret.Secret, timestamp.ToString(CultureInfo.InvariantCulture), signature, _now.AddMinutes(6)));

        Assert.Equal(TimeSpan.FromMinutes(5), tolerance);
    }

    [Fact]
    public void ComputeSignature_MatchesIndependentReceiverCalculation()
    {
        var body = Encoding.UTF8.GetBytes("{\"contactId\":7}");
        const long timestamp = 1797940800L;

        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes("shared-secret"));
        var message = Encoding.UTF8.GetBytes(timestamp + "." + Encoding.UTF8.GetString(body));
        var expected = Convert.ToHexString(hmac.ComputeHash(message)).ToLowerInvariant();

        var header = WebhookSignature.CreateSignatureHeader(body, "shared-secret", timestamp);

        Assert.Equal("sha256=" + expected, header);
    }

    private static bool VerifySignature(
        byte[] body,
        string secret,
        string timestampHeader,
        string? signatureHeader,
        DateTimeOffset? utcNow = null)
    {
        if (string.IsNullOrEmpty(signatureHeader) || !signatureHeader.StartsWith(WebhookSignature.SignaturePrefix, StringComparison.Ordinal))
        {
            return false;
        }

        if (!long.TryParse(timestampHeader, NumberStyles.None, CultureInfo.InvariantCulture, out var timestamp))
        {
            return false;
        }

        var now = utcNow ?? _now;
        var requestTime = DateTimeOffset.FromUnixTimeSeconds(timestamp);
        if ((now - requestTime).Duration() > WebhookSignature.DefaultTimestampTolerance)
        {
            return false;
        }

        byte[] provided;
        try
        {
            provided = Convert.FromHexString(signatureHeader.Substring(WebhookSignature.SignaturePrefix.Length));
        }
        catch (FormatException)
        {
            return false;
        }

        var expected = WebhookSignature.ComputeSignature(body, secret, timestamp);
        return CryptographicOperations.FixedTimeEquals(provided, expected);
    }

    private static WebhookEvent CreateEvent()
    {
        return new WebhookEvent
        {
            WebhookEventId = 1,
            EventId = Guid.NewGuid(),
            EventType = "contact.created",
            OccurredUtc = _now.UtcDateTime,
            SiteId = 1,
            SchemaVersion = 1,
            Payload = "{\"contactId\":7}"
        };
    }

    private static WebhookDelivery CreateDelivery()
    {
        return new WebhookDelivery
        {
            WebhookDeliveryId = 1,
            SiteId = 1,
            EventId = Guid.NewGuid(),
            WebhookSubscriptionId = 1,
            DestinationUrl = "https://example.com/hook"
        };
    }
}
