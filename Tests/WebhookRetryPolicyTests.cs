using System;
using System.Collections.Generic;
using System.Linq;
using StudioElf.Module.WebhookHub.Delivery;

namespace StudioElf.Module.WebhookHub.Tests;

public class WebhookRetryPolicyTests
{
    private static readonly DateTime _now = new(2026, 12, 22, 12, 0, 0, DateTimeKind.Utc);
    private static readonly Guid _deliveryKey = new("11111111-2222-3333-4444-555555555555");

    [Fact]
    public void Classify_SuccessStatusesAreSucceeded()
    {
        foreach (var statusCode in new[] { 200, 201, 202, 204 })
        {
            Assert.Equal(
                WebhookDeliveryOutcome.Succeeded,
                WebhookResponseClassifier.Classify(WebhookHttpResult.Success(statusCode)));
        }
    }

    [Theory]
    [InlineData(408)]
    [InlineData(429)]
    [InlineData(500)]
    [InlineData(502)]
    [InlineData(503)]
    [InlineData(504)]
    public void Classify_TransientStatusesAreRetryable(int statusCode)
    {
        Assert.Equal(
            WebhookDeliveryOutcome.Retry,
            WebhookResponseClassifier.Classify(WebhookHttpResult.Failure(statusCode, "error")));
    }

    [Theory]
    [InlineData(300)]
    [InlineData(301)]
    [InlineData(302)]
    [InlineData(307)]
    [InlineData(400)]
    [InlineData(401)]
    [InlineData(403)]
    [InlineData(404)]
    [InlineData(409)]
    [InlineData(410)]
    [InlineData(422)]
    [InlineData(425)]
    public void Classify_PermanentStatusesAreNotRetried(int statusCode)
    {
        Assert.Equal(
            WebhookDeliveryOutcome.PermanentFailure,
            WebhookResponseClassifier.Classify(WebhookHttpResult.Failure(statusCode, "error")));
    }

    [Fact]
    public void Classify_NetworkOrTimeoutFailureWithoutStatusIsRetryable()
    {
        Assert.Equal(
            WebhookDeliveryOutcome.Retry,
            WebhookResponseClassifier.Classify(WebhookHttpResult.Failure(null, "Network error.")));
    }

    [Fact]
    public void Classify_PermanentFlagWinsOverStatus()
    {
        Assert.Equal(
            WebhookDeliveryOutcome.PermanentFailure,
            WebhookResponseClassifier.Classify(
                WebhookHttpResult.Failure(null, "Destination rejected.", isPermanentFailure: true)));
    }

    [Fact]
    public void Evaluate_FirstFailureUsesBaseDelay()
    {
        var policy = CreatePolicy(baseDelay: 30, maxDelay: 3600, maxAttempts: 5);

        var decision = policy.Evaluate(0, _deliveryKey, _now);

        Assert.True(decision.ShouldRetry);
        Assert.Equal(1, decision.AttemptNumber);
        Assert.Equal(_now.AddSeconds(30), decision.NextAttemptUtc);
        Assert.Equal(DateTimeKind.Utc, decision.NextAttemptUtc.Kind);
    }

    [Fact]
    public void Evaluate_BackoffDoublesPerFailure()
    {
        var policy = CreatePolicy(baseDelay: 30, maxDelay: 3600, maxAttempts: 5);

        Assert.Equal(_now.AddSeconds(30), policy.Evaluate(0, _deliveryKey, _now).NextAttemptUtc);
        Assert.Equal(_now.AddSeconds(60), policy.Evaluate(1, _deliveryKey, _now).NextAttemptUtc);
        Assert.Equal(_now.AddSeconds(120), policy.Evaluate(2, _deliveryKey, _now).NextAttemptUtc);
        Assert.Equal(_now.AddSeconds(240), policy.Evaluate(3, _deliveryKey, _now).NextAttemptUtc);
    }

    [Fact]
    public void Evaluate_BackoffIsCappedAtMaximumDelay()
    {
        var policy = CreatePolicy(baseDelay: 100, maxDelay: 250, maxAttempts: 6);

        var decision = policy.Evaluate(2, _deliveryKey, _now);

        Assert.True(decision.ShouldRetry);
        Assert.Equal(_now.AddSeconds(250), decision.NextAttemptUtc);
    }

    [Fact]
    public void Evaluate_ExhaustedAttemptsAreNotRetried()
    {
        var policy = CreatePolicy(baseDelay: 30, maxDelay: 3600, maxAttempts: 3);

        var decision = policy.Evaluate(2, _deliveryKey, _now);

        Assert.False(decision.ShouldRetry);
        Assert.Equal(3, decision.AttemptNumber);
        Assert.Equal(_now, decision.NextAttemptUtc);
    }

    [Fact]
    public void Evaluate_MaxAttemptsOfOneNeverRetries()
    {
        var policy = CreatePolicy(baseDelay: 30, maxDelay: 3600, maxAttempts: 1);

        var decision = policy.Evaluate(0, _deliveryKey, _now);

        Assert.False(decision.ShouldRetry);
        Assert.Equal(1, decision.AttemptNumber);
    }

    [Fact]
    public void Evaluate_RetryAfterGreaterThanBackoffIsRespected()
    {
        var policy = CreatePolicy(baseDelay: 30, maxDelay: 3600, maxAttempts: 5);

        var decision = policy.Evaluate(0, _deliveryKey, _now, _now.AddSeconds(120));

        Assert.True(decision.ShouldRetry);
        Assert.Equal(_now.AddSeconds(120), decision.NextAttemptUtc);
    }

    [Fact]
    public void Evaluate_RetryAfterShorterThanBackoffDoesNotShortenDelay()
    {
        var policy = CreatePolicy(baseDelay: 60, maxDelay: 3600, maxAttempts: 5);

        var decision = policy.Evaluate(0, _deliveryKey, _now, _now.AddSeconds(10));

        Assert.Equal(_now.AddSeconds(60), decision.NextAttemptUtc);
    }

    [Fact]
    public void Evaluate_PastRetryAfterIsIgnored()
    {
        var policy = CreatePolicy(baseDelay: 30, maxDelay: 3600, maxAttempts: 5);

        var decision = policy.Evaluate(0, _deliveryKey, _now, _now.AddSeconds(-60));

        Assert.Equal(_now.AddSeconds(30), decision.NextAttemptUtc);
    }

    [Fact]
    public void Evaluate_RetryAfterIsCappedAtMaximumDelay()
    {
        var policy = CreatePolicy(baseDelay: 30, maxDelay: 100, maxAttempts: 5);

        var decision = policy.Evaluate(0, _deliveryKey, _now, _now.AddSeconds(500));

        Assert.Equal(_now.AddSeconds(100), decision.NextAttemptUtc);
    }

    [Fact]
    public void Evaluate_JitterIsDeterministicForSameDelivery()
    {
        var policy = CreatePolicy(baseDelay: 100, maxDelay: 3600, maxAttempts: 5, jitterPercent: 20);

        var first = policy.Evaluate(0, _deliveryKey, _now);
        var second = policy.Evaluate(0, _deliveryKey, _now);

        Assert.Equal(first.NextAttemptUtc, second.NextAttemptUtc);
    }

    [Fact]
    public void Evaluate_JitterStaysWithinConfiguredBoundsAndSpreadsDeliveries()
    {
        var policy = CreatePolicy(baseDelay: 100, maxDelay: 3600, maxAttempts: 5, jitterPercent: 20);
        var delays = new List<DateTime>();

        for (var index = 1; index <= 40; index++)
        {
            var key = new Guid(index, 1, 1, new byte[8]);
            var decision = policy.Evaluate(0, key, _now);
            delays.Add(decision.NextAttemptUtc);
            var seconds = (decision.NextAttemptUtc - _now).TotalSeconds;
            Assert.InRange(seconds, 80, 120);
        }

        Assert.True(delays.Distinct().Count() > 1);
    }

    private static WebhookRetryPolicy CreatePolicy(
        int baseDelay,
        int maxDelay,
        int maxAttempts,
        int jitterPercent = 0)
    {
        return new WebhookRetryPolicy(new WebhookDeliveryWorkerOptions
        {
            BaseRetryDelaySeconds = baseDelay,
            MaxRetryDelaySeconds = maxDelay,
            MaxAttempts = maxAttempts,
            RetryJitterPercent = jitterPercent
        });
    }
}
