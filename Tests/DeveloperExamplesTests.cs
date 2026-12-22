using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using StudioElf.Module.WebhookHub.Delivery;
using StudioElf.Module.WebhookHubExample;
using StudioElf.Module.WebhookHubExamples.Business;
using StudioElf.Module.WebhookHubExamples.Business.Events;
using StudioElf.Module.WebhookHubExamples.Receiver;
using StudioElf.WebhookHub.Testing;

namespace StudioElf.Module.WebhookHub.Tests;

public class DeveloperExamplesTests
{
    private static readonly DateTimeOffset _now = new(2026, 12, 22, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void MinimalExampleRegistration_IncludesDescriptiveMetadata()
    {
        var registration = ContactCreatedEventRegistration.Create();

        Assert.Equal("contact.created", registration.EventType);
        Assert.Equal(1, registration.SchemaVersion);
        Assert.Equal("Contact created", registration.DisplayName);
        Assert.Equal("Published after a CRM contact is created.", registration.Description);
        Assert.Equal("StudioElf.Module.WebhookHubExample", registration.Publisher);
    }

    [Fact]
    public async Task BusinessExample_PublishesTicketCreatedAndClosedWithModuleContext()
    {
        var publisher = new RecordingWebhookEventPublisher();
        var service = new HelpdeskTicketService(publisher, moduleId: 17);

        await service.CreateTicketAsync(100, "  Printer offline  ");
        await service.CloseTicketAsync(100, "Restarted spooler");

        var created = Assert.Single(publisher.GetEvents<TicketCreatedEvent>());
        Assert.Equal(100, created.TicketId);
        Assert.Equal("Printer offline", created.Subject);
        Assert.NotEqual(default, created.CreatedUtc);
        Assert.Equal(DateTimeKind.Utc, created.CreatedUtc.Kind);

        var closed = Assert.Single(publisher.GetEvents<TicketClosedEvent>());
        Assert.Equal(100, closed.TicketId);
        Assert.Equal("Restarted spooler", closed.Resolution);
        Assert.Equal(DateTimeKind.Utc, closed.ClosedUtc.Kind);

        Assert.All(publisher.PublishedEvents, item => Assert.Equal(17, item.ModuleId));
    }

    [Fact]
    public async Task BusinessExample_BusinessValidationFailurePublishesNothing()
    {
        var publisher = new RecordingWebhookEventPublisher();
        var service = new HelpdeskTicketService(publisher);

        await Assert.ThrowsAsync<ArgumentException>(() => service.CreateTicketAsync(1, " "));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => service.CreateTicketAsync(0, "Subject"));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => service.CloseTicketAsync(0, "Done"));

        Assert.Equal(0, publisher.Count);
    }

    [Fact]
    public async Task BusinessExample_CancellationPreventsPublishing()
    {
        var publisher = new RecordingWebhookEventPublisher();
        var service = new HelpdeskTicketService(publisher);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => service.CreateTicketAsync(1, "Subject", cancellation.Token));

        Assert.Equal(0, publisher.Count);
    }

    [Fact]
    public async Task BusinessExample_PublishingFailurePropagates()
    {
        var publisher = new RecordingWebhookEventPublisher();
        publisher.QueueFailure(new InvalidOperationException("Hub unavailable"));
        var service = new HelpdeskTicketService(publisher);

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.CreateTicketAsync(5, "Subject"));
    }

    [Fact]
    public void BusinessExample_RegistersMultipleEventTypesWithMetadata()
    {
        var registrations = HelpdeskEventRegistrations.CreateAll();

        Assert.Equal(2, registrations.Count);
        Assert.Contains(registrations, item => item.EventType == "helpdesk.ticket.created" && item.SchemaVersion == 1);
        Assert.Contains(registrations, item => item.EventType == "helpdesk.ticket.closed" && item.SchemaVersion == 1);
        Assert.All(registrations, item =>
        {
            Assert.Equal("StudioElf.Module.Helpdesk", item.Publisher);
            Assert.False(string.IsNullOrWhiteSpace(item.DisplayName));
            Assert.False(string.IsNullOrWhiteSpace(item.Description));
        });
    }

    [Fact]
    public async Task ReceiverExample_AcceptsSignedRequestAndHandlesDuplicates()
    {
        var body = CreateEnvelopeBytes(Guid.NewGuid(), "helpdesk.ticket.created");
        var headers = SignHeaders(body, TestSigningSecret.Secret, _now);
        var receiver = CreateReceiver(TestSigningSecret.Secret);

        var first = await receiver.ReceiveAsync(body, headers);
        var duplicate = await receiver.ReceiveAsync(body, headers);

        Assert.Equal(WebhookReceiveStatus.Accepted, first.Status);
        Assert.Equal("helpdesk.ticket.created", first.EventType);
        Assert.Equal(WebhookReceiveStatus.Duplicate, duplicate.Status);
        Assert.Equal(first.EventId, duplicate.EventId);
    }

    [Fact]
    public async Task ReceiverExample_RejectsTamperedStaleWrongSecretAndMissingHeaders()
    {
        var body = CreateEnvelopeBytes(Guid.NewGuid(), "crm.contact.created");
        var receiver = CreateReceiver(TestSigningSecret.Secret);

        var headers = SignHeaders(body, TestSigningSecret.Secret, _now);
        var tampered = (byte[])body.Clone();
        tampered[tampered.Length - 1] = (byte)' ';
        Assert.Equal(WebhookReceiveStatus.Unauthorized, (await receiver.ReceiveAsync(tampered, headers)).Status);

        var wrongSecret = SignHeaders(body, "wrong-secret", _now);
        Assert.Equal(WebhookReceiveStatus.Unauthorized, (await receiver.ReceiveAsync(body, wrongSecret)).Status);

        var stale = SignHeaders(body, TestSigningSecret.Secret, _now.AddMinutes(-10));
        Assert.Equal(WebhookReceiveStatus.Unauthorized, (await receiver.ReceiveAsync(body, stale)).Status);

        Assert.Equal(WebhookReceiveStatus.BadRequest, (await receiver.ReceiveAsync(body, new Dictionary<string, string>())).Status);
    }

    [Fact]
    public async Task ReceiverExample_RejectsSignedInvalidJson()
    {
        var body = Encoding.UTF8.GetBytes("not json");
        var headers = SignHeaders(body, TestSigningSecret.Secret, _now);
        var receiver = CreateReceiver(TestSigningSecret.Secret);

        Assert.Equal(WebhookReceiveStatus.BadRequest, (await receiver.ReceiveAsync(body, headers)).Status);
    }

    private static WebhookReceiverExample CreateReceiver(string secret)
    {
        return new WebhookReceiverExample(
            secret,
            new InMemoryWebhookIdempotencyStore(),
            new FixedTimeProvider(_now));
    }

    private static byte[] CreateEnvelopeBytes(Guid eventId, string eventType)
    {
        return Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new
        {
            eventId,
            eventType,
            occurredUtc = _now.UtcDateTime,
            siteId = 1,
            schemaVersion = 1,
            payload = new { test = true }
        }));
    }

    private static Dictionary<string, string> SignHeaders(byte[] body, string secret, DateTimeOffset signedAt)
    {
        var timestamp = signedAt.ToUnixTimeSeconds();
        return new Dictionary<string, string>
        {
            [WebhookSignature.EventIdHeader] = Guid.NewGuid().ToString(),
            [WebhookSignature.TimestampHeader] = timestamp.ToString(CultureInfo.InvariantCulture),
            [WebhookSignature.SignatureHeader] = WebhookSignature.CreateSignatureHeader(body, secret, timestamp)
        };
    }
}
