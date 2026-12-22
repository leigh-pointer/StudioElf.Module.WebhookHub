using System;
using System.Linq;
using StudioElf.Module.WebhookHub.Events;
using StudioElf.WebhookHub.Abstractions;

namespace StudioElf.Module.WebhookHub.Tests;

public class WebhookEventRegistryTests
{
    private sealed class FirstEvent
    {
        public int Value { get; set; }
    }

    private sealed class SecondEvent
    {
        public string Value { get; set; } = string.Empty;
    }

    [Fact]
    public void Register_RegistersEventTypeAndSchemaVersion()
    {
        var registry = new WebhookEventRegistry();

        registry.Register<FirstEvent>("first.event", 3);

        Assert.True(registry.TryGetRegistration(typeof(FirstEvent), out var registration));
        Assert.Equal("first.event", registration.EventType);
        Assert.Equal(3, registration.SchemaVersion);
        Assert.Equal(typeof(FirstEvent), registration.EventClrType);
        Assert.Contains("first.event", registry.GetRegisteredEvents());
    }

    [Fact]
    public void Register_UsesSchemaVersionOneByDefault()
    {
        var registry = new WebhookEventRegistry();

        registry.Register<FirstEvent>("first.event");

        Assert.True(registry.TryGetRegistration(typeof(FirstEvent), out var registration));
        Assert.Equal(1, registration.SchemaVersion);
    }

    [Fact]
    public void Register_DuplicatePayloadTypeThrows()
    {
        var registry = new WebhookEventRegistry();
        registry.Register<FirstEvent>("first.event");

        var exception = Assert.Throws<InvalidOperationException>(
            () => registry.Register<FirstEvent>("first.other"));

        Assert.Contains(nameof(FirstEvent), exception.Message);
    }

    [Fact]
    public void Register_DuplicateEventTypeThrows()
    {
        var registry = new WebhookEventRegistry();
        registry.Register<FirstEvent>("shared.event");

        Assert.Throws<InvalidOperationException>(() => registry.Register<SecondEvent>("shared.event"));
    }

    [Fact]
    public void Register_DuplicateEventTypeIsCaseInsensitive()
    {
        var registry = new WebhookEventRegistry();
        registry.Register<FirstEvent>("contact.created");

        Assert.Throws<InvalidOperationException>(() => registry.Register<SecondEvent>("Contact.Created"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Register_InvalidEventTypeThrows(string eventType)
    {
        var registry = new WebhookEventRegistry();

        Assert.Throws<ArgumentException>(() => registry.Register<FirstEvent>(eventType));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Register_InvalidSchemaVersionThrows(int schemaVersion)
    {
        var registry = new WebhookEventRegistry();

        Assert.Throws<ArgumentOutOfRangeException>(
            () => registry.Register<FirstEvent>("first.event", schemaVersion));
    }

    [Fact]
    public void Constructor_RegistersStartupDescriptors()
    {
        var descriptors = new[]
        {
            new WebhookEventRegistration(typeof(FirstEvent), "first.event", 2),
            new WebhookEventRegistration(typeof(SecondEvent), "second.event", 1)
        };

        var registry = new WebhookEventRegistry(descriptors);

        Assert.Equal(2, registry.GetRegisteredEvents().Count);
        Assert.True(registry.TryGetRegistration(typeof(SecondEvent), out var registration));
        Assert.Equal("second.event", registration.EventType);
    }

    [Fact]
    public void Constructor_DuplicateStartupDescriptorsThrow()
    {
        var descriptors = new[]
        {
            new WebhookEventRegistration(typeof(FirstEvent), "first.event"),
            new WebhookEventRegistration(typeof(FirstEvent), "first.event")
        };

        Assert.Throws<InvalidOperationException>(() => new WebhookEventRegistry(descriptors));
    }

    [Fact]
    public void TryGetRegistration_UnknownPayloadTypeReturnsFalse()
    {
        var registry = new WebhookEventRegistry();

        Assert.False(registry.TryGetRegistration(typeof(FirstEvent), out _));
    }

    [Fact]
    public void TryGetRegistration_ByEventType_IsCaseInsensitive()
    {
        var registry = new WebhookEventRegistry();
        registry.Register<FirstEvent>("contact.created", 2);

        Assert.True(registry.TryGetRegistration("CONTACT.CREATED", out var registration));
        Assert.Equal(typeof(FirstEvent), registration.EventClrType);
        Assert.Equal(2, registration.SchemaVersion);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void TryGetRegistration_InvalidEventTypeReturnsFalse(string eventType)
    {
        var registry = new WebhookEventRegistry();

        Assert.False(registry.TryGetRegistration(eventType, out _));
    }

    [Fact]
    public void GetRegisteredEvents_ReturnsSnapshot()
    {
        var registry = new WebhookEventRegistry();
        registry.Register<FirstEvent>("first.event");

        var snapshot = registry.GetRegisteredEvents();
        registry.Register<SecondEvent>("second.event");

        Assert.Single(snapshot);
        Assert.Equal(2, registry.GetRegisteredEvents().Count());
    }

    [Fact]
    public void GetRegistrations_ReturnsDescriptorsWithOptionalMetadata()
    {
        var registry = new WebhookEventRegistry(new[]
        {
            new WebhookEventRegistration(
                typeof(FirstEvent),
                "first.event",
                3,
                " First event ",
                "First event description",
                "Test.Publisher"),
            new WebhookEventRegistration(typeof(SecondEvent), "second.event")
        });

        var registrations = registry.GetRegistrations();

        Assert.Equal(2, registrations.Count);
        var first = registrations.Single(item => item.EventType == "first.event");
        Assert.Equal(3, first.SchemaVersion);
        Assert.Equal("First event", first.DisplayName);
        Assert.Equal("First event description", first.Description);
        Assert.Equal("Test.Publisher", first.Publisher);

        var second = registrations.Single(item => item.EventType == "second.event");
        Assert.Null(second.DisplayName);
        Assert.Null(second.Description);
        Assert.Null(second.Publisher);
    }

    [Fact]
    public void Registration_BlankOptionalMetadataBecomesNull()
    {
        var registration = new WebhookEventRegistration(
            typeof(FirstEvent),
            "first.event",
            displayName: "   ",
            description: "",
            publisher: "  ");

        Assert.Null(registration.DisplayName);
        Assert.Null(registration.Description);
        Assert.Null(registration.Publisher);
    }
}
