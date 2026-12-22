using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using StudioElf.Module.WebhookHub.Delivery;
using StudioElf.Module.WebhookHub.Models;

namespace StudioElf.Module.WebhookHub.Tests;

public class WebhookHttpTransportTests
{
    private static readonly DateTime _occurredUtc = new(2026, 12, 22, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task SendAsync_SendsPersistedEnvelopeWithJsonContent()
    {
        var handler = RecordingHttpMessageHandler.Respond(HttpStatusCode.OK);
        var validator = new FakeDestinationValidator();
        var transport = CreateTransport(handler, validator);
        var webhookEvent = CreateEvent();
        var delivery = CreateDelivery();

        var result = await transport.SendAsync(webhookEvent, delivery, 30, TestSigningSecret.Secret);

        Assert.True(result.Succeeded);
        Assert.Equal(200, result.StatusCode);

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal(new Uri("https://example.com/hook"), request.RequestUri);
        Assert.StartsWith("application/json", request.ContentType, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(webhookEvent.EventId.ToString(), request.Headers[WebhookHttpTransport.EventIdHeader]);
        Assert.Single(validator.ValidatedUris);

        using var document = JsonDocument.Parse(request.Body);
        var root = document.RootElement;
        Assert.Equal(webhookEvent.EventId, root.GetProperty("eventId").GetGuid());
        Assert.Equal(webhookEvent.EventType, root.GetProperty("eventType").GetString());
        Assert.Equal(webhookEvent.OccurredUtc, root.GetProperty("occurredUtc").GetDateTime());
        Assert.Equal(webhookEvent.SiteId, root.GetProperty("siteId").GetInt32());
        Assert.Equal(webhookEvent.ModuleId, root.GetProperty("moduleId").GetInt32());
        Assert.Equal(webhookEvent.SchemaVersion, root.GetProperty("schemaVersion").GetInt32());

        var payload = root.GetProperty("payload");
        Assert.Equal(JsonValueKind.Object, payload.ValueKind);
        Assert.Equal(7, payload.GetProperty("contactId").GetInt32());
        Assert.Equal("person@example.com", payload.GetProperty("email").GetString());
    }

    [Fact]
    public async Task SendAsync_UsesDestinationUrlSnapshot()
    {
        var handler = RecordingHttpMessageHandler.Respond(HttpStatusCode.OK);
        var transport = CreateTransport(handler, new FakeDestinationValidator());
        var delivery = CreateDelivery("https://snapshot.example.com/hook");

        await transport.SendAsync(CreateEvent(), delivery, 30, TestSigningSecret.Secret);

        Assert.Equal(new Uri("https://snapshot.example.com/hook"), Assert.Single(handler.Requests).RequestUri);
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    [InlineData(HttpStatusCode.Found)]
    public async Task SendAsync_NonSuccessStatusReturnsFailure(HttpStatusCode statusCode)
    {
        var handler = RecordingHttpMessageHandler.Respond(statusCode);
        var transport = CreateTransport(handler, new FakeDestinationValidator());

        var result = await transport.SendAsync(CreateEvent(), CreateDelivery(), 30, TestSigningSecret.Secret);

        Assert.False(result.Succeeded);
        Assert.Equal((int)statusCode, result.StatusCode);
        Assert.Equal($"HTTP status {(int)statusCode}.", result.Error);
        Assert.False(result.IsPermanentFailure);
    }

    [Fact]
    public async Task SendAsync_ParsesRetryAfterDeltaSeconds()
    {
        var now = new DateTimeOffset(2026, 12, 22, 12, 0, 0, TimeSpan.Zero);
        var handler = new RecordingHttpMessageHandler((request, cancellationToken) =>
        {
            var response = new HttpResponseMessage((HttpStatusCode)429);
            response.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(90));
            return Task.FromResult(response);
        });
        var transport = CreateTransport(handler, new FakeDestinationValidator(), new FixedTimeProvider(now));

        var result = await transport.SendAsync(CreateEvent(), CreateDelivery(), 30, TestSigningSecret.Secret);

        Assert.False(result.Succeeded);
        Assert.Equal(429, result.StatusCode);
        Assert.Equal(now.UtcDateTime.AddSeconds(90), result.RetryAfterUtc);
        Assert.Equal(DateTimeKind.Utc, result.RetryAfterUtc!.Value.Kind);
    }

    [Fact]
    public async Task SendAsync_ParsesRetryAfterHttpDate()
    {
        var now = new DateTimeOffset(2026, 12, 22, 12, 0, 0, TimeSpan.Zero);
        var retryDate = new DateTimeOffset(2026, 12, 22, 13, 0, 0, TimeSpan.Zero);
        var handler = new RecordingHttpMessageHandler((request, cancellationToken) =>
        {
            var response = new HttpResponseMessage((HttpStatusCode)503);
            response.Headers.RetryAfter = new RetryConditionHeaderValue(retryDate);
            return Task.FromResult(response);
        });
        var transport = CreateTransport(handler, new FakeDestinationValidator(), new FixedTimeProvider(now));

        var result = await transport.SendAsync(CreateEvent(), CreateDelivery(), 30, TestSigningSecret.Secret);

        Assert.False(result.Succeeded);
        Assert.Equal(503, result.StatusCode);
        Assert.Equal(retryDate.UtcDateTime, result.RetryAfterUtc);
    }

    [Fact]
    public async Task SendAsync_NetworkErrorReturnsSanitisedFailure()
    {
        var handler = RecordingHttpMessageHandler.Throw(new HttpRequestException("connect to https://secret.internal/hook failed"));
        var transport = CreateTransport(handler, new FakeDestinationValidator());

        var result = await transport.SendAsync(CreateEvent(), CreateDelivery(), 30, TestSigningSecret.Secret);

        Assert.False(result.Succeeded);
        Assert.Null(result.StatusCode);
        Assert.Equal("Network error.", result.Error);
        Assert.DoesNotContain("secret.internal", result.Error);
    }

    [Fact]
    public async Task SendAsync_TimeoutReturnsFailure()
    {
        var handler = new RecordingHttpMessageHandler(async (request, cancellationToken) =>
        {
            await Task.Delay(TimeSpan.FromSeconds(5), cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK);
        });
        var transport = CreateTransport(handler, new FakeDestinationValidator());

        var result = await transport.SendAsync(CreateEvent(), CreateDelivery(), 1, TestSigningSecret.Secret);

        Assert.False(result.Succeeded);
        Assert.Null(result.StatusCode);
        Assert.Equal("Request timed out.", result.Error);
    }

    [Fact]
    public async Task SendAsync_CallerCancellationPropagates()
    {
        var handler = new RecordingHttpMessageHandler(async (request, cancellationToken) =>
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK);
        });
        var transport = CreateTransport(handler, new FakeDestinationValidator());
        using var cancellation = new CancellationTokenSource();
        cancellation.CancelAfter(TimeSpan.FromMilliseconds(100));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => transport.SendAsync(CreateEvent(), CreateDelivery(), 30, TestSigningSecret.Secret, cancellation.Token));
    }

    [Fact]
    public async Task SendAsync_RejectedDestinationDoesNotSendRequest()
    {
        var handler = RecordingHttpMessageHandler.Respond(HttpStatusCode.OK);
        var validator = new FakeDestinationValidator { Allow = false };
        var transport = CreateTransport(handler, validator);

        var result = await transport.SendAsync(CreateEvent(), CreateDelivery(), 30, TestSigningSecret.Secret);

        Assert.False(result.Succeeded);
        Assert.True(result.IsPermanentFailure);
        Assert.StartsWith("Destination rejected", result.Error, StringComparison.Ordinal);
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task SendAsync_InvalidUrlReturnsFailureWithoutValidation()
    {
        var handler = RecordingHttpMessageHandler.Respond(HttpStatusCode.OK);
        var validator = new FakeDestinationValidator();
        var transport = CreateTransport(handler, validator);

        var result = await transport.SendAsync(CreateEvent(), CreateDelivery("not-a-url"), 30, TestSigningSecret.Secret);

        Assert.False(result.Succeeded);
        Assert.True(result.IsPermanentFailure);
        Assert.Equal("Destination URL is invalid.", result.Error);
        Assert.Empty(validator.ValidatedUris);
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task SendAsync_InvalidPersistedPayloadReturnsFailure()
    {
        var handler = RecordingHttpMessageHandler.Respond(HttpStatusCode.OK);
        var transport = CreateTransport(handler, new FakeDestinationValidator());
        var webhookEvent = CreateEvent();
        webhookEvent.Payload = "{not valid json";

        var result = await transport.SendAsync(webhookEvent, CreateDelivery(), 30, TestSigningSecret.Secret);

        Assert.False(result.Succeeded);
        Assert.True(result.IsPermanentFailure);
        Assert.Equal("Persisted event payload is invalid JSON.", result.Error);
        Assert.Empty(handler.Requests);
    }

    private static WebhookHttpTransport CreateTransport(
        RecordingHttpMessageHandler handler,
        IWebhookDestinationValidator validator,
        TimeProvider? timeProvider = null)
    {
        return new WebhookHttpTransport(
            new FakeHttpClientFactory { Handler = handler },
            validator,
            timeProvider);
    }

    private static WebhookEvent CreateEvent()
    {
        return new WebhookEvent
        {
            WebhookEventId = 1,
            EventId = Guid.NewGuid(),
            EventType = "contact.created",
            OccurredUtc = _occurredUtc,
            SiteId = 4,
            ModuleId = 9,
            SchemaVersion = 2,
            Payload = "{\"contactId\":7,\"email\":\"person@example.com\"}"
        };
    }

    private static WebhookDelivery CreateDelivery(string destinationUrl = "https://example.com/hook")
    {
        return new WebhookDelivery
        {
            WebhookDeliveryId = 11,
            SiteId = 4,
            EventId = Guid.NewGuid(),
            WebhookSubscriptionId = 2,
            DestinationUrl = destinationUrl,
            Status = Enums.WebhookDeliveryStatus.Processing,
            LeaseId = Guid.NewGuid()
        };
    }
}
