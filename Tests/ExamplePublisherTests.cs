using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using StudioElf.Module.WebhookHubExample;
using StudioElf.WebhookHub.Abstractions;

namespace StudioElf.Module.WebhookHub.Tests;

public class ExamplePublisherTests
{
    private sealed class RecordingPublisher : IWebhookEventPublisher
    {
        public List<(Type EventType, object Payload)> Published { get; } = new();

        public Task PublishAsync<TEvent>(TEvent eventData, CancellationToken cancellationToken = default)
            where TEvent : class
        {
            Published.Add((typeof(TEvent), eventData));
            return Task.CompletedTask;
        }

        public Task PublishAsync<TEvent>(
            TEvent eventData,
            WebhookEventPublishContext context,
            CancellationToken cancellationToken = default)
            where TEvent : class
        {
            Published.Add((typeof(TEvent), eventData));
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task CreateContactAsync_PublishesContactCreatedEvent()
    {
        var publisher = new RecordingPublisher();
        var service = new ContactService(publisher);

        await service.CreateContactAsync(17, "contact@example.com");

        var published = Assert.Single(publisher.Published);
        Assert.Equal(typeof(ContactCreatedEvent), published.EventType);
        var payload = Assert.IsType<ContactCreatedEvent>(published.Payload);
        Assert.Equal(17, payload.ContactId);
        Assert.Equal("contact@example.com", payload.Email);
    }

    [Fact]
    public void Registration_ExposesStableEventTypeAndVersion()
    {
        var registration = ContactCreatedEventRegistration.Create();

        Assert.Equal("contact.created", registration.EventType);
        Assert.Equal(1, registration.SchemaVersion);
        Assert.Equal(typeof(ContactCreatedEvent), registration.EventClrType);
    }
}
