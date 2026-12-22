using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using StudioElf.WebhookHub.Abstractions;
using StudioElf.WebhookHub.Testing;

namespace StudioElf.Module.WebhookHub.Tests;

public class WebhookEventTestingTests
{
    private sealed class FirstEvent
    {
        public int Value { get; set; }
    }

    private sealed class SecondEvent
    {
        public string Name { get; set; } = string.Empty;
    }

    [Fact]
    public async Task RecordingPublisher_RecordsEventsInOrderAndRetrievesByType()
    {
        var publisher = new RecordingWebhookEventPublisher();

        await publisher.PublishAsync(new FirstEvent { Value = 1 });
        await publisher.PublishAsync(new SecondEvent { Name = "two" });
        await publisher.PublishAsync(new FirstEvent { Value = 3 });

        Assert.Equal(3, publisher.Count);
        Assert.Equal(3, publisher.PublishedEvents.Count);
        Assert.Equal(new[] { 1, 3 }, publisher.GetEvents<FirstEvent>().Select(item => item.Value));
        Assert.Equal("two", publisher.GetLast<SecondEvent>()!.Name);
        Assert.Equal(3, publisher.GetLast<FirstEvent>()!.Value);
    }

    [Fact]
    public async Task RecordingPublisher_RecordsContextAndCancellationToken()
    {
        var publisher = new RecordingWebhookEventPublisher();
        using var cancellation = new CancellationTokenSource();

        await publisher.PublishAsync(
            new FirstEvent { Value = 1 },
            new WebhookEventPublishContext { ModuleId = 42 },
            cancellation.Token);

        var recorded = Assert.Single(publisher.PublishedEvents);
        Assert.Equal(42, recorded.ModuleId);
        Assert.Equal(cancellation.Token, recorded.CancellationToken);
    }

    [Fact]
    public async Task RecordingPublisher_PreCancelledTokenThrowsWithoutRecording()
    {
        var publisher = new RecordingWebhookEventPublisher();
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => publisher.PublishAsync(new FirstEvent(), cancellation.Token));

        Assert.Equal(0, publisher.Count);
    }

    [Fact]
    public async Task RecordingPublisher_QueuedFailuresThrowInOrderWithoutRecording()
    {
        var publisher = new RecordingWebhookEventPublisher();
        publisher.QueueFailure(new InvalidOperationException("first failure"));
        publisher.QueueFailure(new TimeoutException("second failure"));

        var first = await Assert.ThrowsAsync<InvalidOperationException>(() => publisher.PublishAsync(new FirstEvent()));
        var second = await Assert.ThrowsAsync<TimeoutException>(() => publisher.PublishAsync(new FirstEvent()));
        await publisher.PublishAsync(new FirstEvent { Value = 9 });

        Assert.Equal("first failure", first.Message);
        Assert.Equal("second failure", second.Message);
        Assert.Single(publisher.GetEvents<FirstEvent>());
    }

    [Fact]
    public async Task RecordingPublisher_NextFailureAppliesOnce()
    {
        var publisher = new RecordingWebhookEventPublisher
        {
            NextFailure = new InvalidOperationException("once")
        };

        await Assert.ThrowsAsync<InvalidOperationException>(() => publisher.PublishAsync(new FirstEvent()));
        await publisher.PublishAsync(new FirstEvent());

        Assert.Equal(1, publisher.Count);
        Assert.Null(publisher.NextFailure);
    }

    [Fact]
    public async Task RecordingPublisher_ClearRemovesEventsAndFailures()
    {
        var publisher = new RecordingWebhookEventPublisher();
        publisher.QueueFailure(new InvalidOperationException("failure"));
        await Assert.ThrowsAsync<InvalidOperationException>(() => publisher.PublishAsync(new FirstEvent()));
        await publisher.PublishAsync(new FirstEvent());

        publisher.Clear();

        Assert.Equal(0, publisher.Count);
        await publisher.PublishAsync(new FirstEvent());
        Assert.Equal(1, publisher.Count);
    }
}
