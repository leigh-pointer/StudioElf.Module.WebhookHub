using System;
using System.Text.Json;
using StudioElf.Module.WebhookHub.Events;
using StudioElf.WebhookHub.Abstractions;

namespace StudioElf.Module.WebhookHub.Tests;

public class WebhookEventEnvelopeFactoryTests
{
    private sealed class SampleEvent
    {
        public int ContactId { get; set; }

        public string Email { get; set; } = string.Empty;
    }

    private static readonly DateTimeOffset _now = new(2026, 12, 4, 10, 15, 30, TimeSpan.Zero);

    private static (WebhookEventEnvelopeFactory Factory, WebhookEventRegistration Registration) CreateFactory()
    {
        return (
            new WebhookEventEnvelopeFactory(new FixedTimeProvider(_now)),
            new WebhookEventRegistration(typeof(SampleEvent), "contact.created", 4));
    }

    [Fact]
    public void Create_GeneratesUniqueEventIdentity()
    {
        var (factory, registration) = CreateFactory();
        var payload = new SampleEvent { ContactId = 1, Email = "one@example.com" };

        var first = factory.Create(payload, registration, 1);
        var second = factory.Create(payload, registration, 1);

        Assert.NotEqual(Guid.Empty, first.EventId);
        Assert.NotEqual(first.EventId, second.EventId);
    }

    [Fact]
    public void Create_UsesUtcOccurrenceTimestamp()
    {
        var (factory, registration) = CreateFactory();

        var envelope = factory.Create(new SampleEvent(), registration, 1);

        Assert.Equal(_now.UtcDateTime, envelope.OccurredUtc);
        Assert.Equal(DateTimeKind.Utc, envelope.OccurredUtc.Kind);
    }

    [Fact]
    public void Create_AssociatesSiteModuleAndSchemaContext()
    {
        var (factory, registration) = CreateFactory();

        var envelope = factory.Create(new SampleEvent(), registration, 12, 34);

        Assert.Equal(12, envelope.SiteId);
        Assert.Equal(34, envelope.ModuleId);
        Assert.Equal(4, envelope.SchemaVersion);
        Assert.Equal("contact.created", envelope.EventType);
    }

    [Fact]
    public void Create_SerialisesPayloadAsCamelCaseJson()
    {
        var (factory, registration) = CreateFactory();
        var payload = new SampleEvent { ContactId = 7, Email = "person@example.com" };

        var envelope = factory.Create(payload, registration, 1);

        using var document = JsonDocument.Parse(envelope.Payload);
        Assert.Equal(7, document.RootElement.GetProperty("contactId").GetInt32());
        Assert.Equal("person@example.com", document.RootElement.GetProperty("email").GetString());
    }

    [Fact]
    public void Create_NullPayloadThrows()
    {
        var (factory, registration) = CreateFactory();

        Assert.Throws<ArgumentNullException>(() => factory.Create<SampleEvent>(null!, registration, 1));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_InvalidSiteThrows(int siteId)
    {
        var (factory, registration) = CreateFactory();

        Assert.Throws<ArgumentOutOfRangeException>(
            () => factory.Create(new SampleEvent(), registration, siteId));
    }

    [Fact]
    public void Create_MismatchedRegistrationThrows()
    {
        var factory = new WebhookEventEnvelopeFactory(new FixedTimeProvider(_now));
        var registration = new WebhookEventRegistration(typeof(string), "wrong.event");

        Assert.Throws<ArgumentException>(() => factory.Create(new SampleEvent(), registration, 1));
    }
}
