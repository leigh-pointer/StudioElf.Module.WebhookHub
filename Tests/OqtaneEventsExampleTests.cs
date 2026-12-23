using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Oqtane.Infrastructure;
using Oqtane.Models;
using StudioElf.Module.WebhookHub.Delivery;
using StudioElf.Module.WebhookHub.Events;
using StudioElf.Module.WebhookHub.OqtaneEvents;
using StudioElf.Module.WebhookHub.OqtaneEvents.Configuration;
using StudioElf.Module.WebhookHub.OqtaneEvents.Events;
using StudioElf.Module.WebhookHub.OqtaneEvents.Subscribers;
using StudioElf.Module.WebhookHub.Services;
using StudioElf.Module.WebhookHubExamples.Receiver;
using StudioElf.WebhookHub.Abstractions;
using StudioElf.WebhookHub.EventReceiver;
using WebhookEventEntity = StudioElf.Module.WebhookHub.Models.WebhookEvent;

namespace StudioElf.Module.WebhookHub.Tests;

public class OqtaneEventsExampleTests
{
    private static readonly DateTimeOffset _now = new(2026, 12, 22, 12, 0, 0, TimeSpan.Zero);
    private const string TestSecret = TestSigningSecret.Secret;

    private sealed class CapturedPublish
    {
        public object Payload { get; init; } = new object();

        public Alias? Alias { get; init; }

        public int? ModuleId { get; init; }
    }

    private sealed class ContextCapturingPublisher : IWebhookEventPublisher
    {
        private readonly FakeTenantManager _tenantManager;

        public ContextCapturingPublisher(FakeTenantManager tenantManager)
        {
            _tenantManager = tenantManager;
        }

        public Exception? Failure { get; set; }

        public List<CapturedPublish> Published { get; } = new();

        public Task PublishAsync<TEvent>(TEvent eventData, CancellationToken cancellationToken = default)
            where TEvent : class
        {
            return RecordAsync(eventData, null);
        }

        public Task PublishAsync<TEvent>(
            TEvent eventData,
            WebhookEventPublishContext context,
            CancellationToken cancellationToken = default)
            where TEvent : class
        {
            return RecordAsync(eventData, context.ModuleId);
        }

        private Task RecordAsync(object payload, int? moduleId)
        {
            if (Failure != null)
            {
                throw Failure;
            }

            Published.Add(new CapturedPublish
            {
                Payload = payload,
                Alias = _tenantManager.Alias == null ? null : new Alias
                {
                    TenantId = _tenantManager.Alias.TenantId,
                    SiteId = _tenantManager.Alias.SiteId
                },
                ModuleId = moduleId
            });

            return Task.CompletedTask;
        }
    }

    private static (OqtaneFrameworkEventSubscriber Subscriber, ContextCapturingPublisher Publisher, RecordingLogManager Log)
        CreateSubscriber(OqtaneEventsOptions? options = null)
    {
        var tenantManager = new FakeTenantManager();
        var publisher = new ContextCapturingPublisher(tenantManager);
        var log = new RecordingLogManager();
        var services = new ServiceCollection();
        services.AddSingleton<ITenantManager>(tenantManager);
        services.AddSingleton<IWebhookEventPublisher>(publisher);
        services.AddSingleton<ILogManager>(log);
        var provider = services.BuildServiceProvider();
        var subscriber = new OqtaneFrameworkEventSubscriber(
            provider.GetRequiredService<IServiceScopeFactory>(),
            options ?? new OqtaneEventsOptions());
        return (subscriber, publisher, log);
    }

    private static SyncEvent CreateSyncEvent(string action, int tenantId = 2, int siteId = 5)
    {
        return new SyncEvent
        {
            TenantId = tenantId,
            SiteId = siteId,
            EntityName = "Page",
            EntityId = 15,
            Action = action,
            ModifiedOn = _now.UtcDateTime
        };
    }

    [Theory]
    [InlineData("Create")]
    [InlineData("Update")]
    [InlineData("Delete")]
    [InlineData("Login")]
    [InlineData("Logout")]
    [InlineData("Download")]
    public void Subscriber_SupportedActions_PublishReferencePayloadWithOriginatingContext(string action)
    {
        var (subscriber, publisher, log) = CreateSubscriber();

        subscriber.EntityChanged(CreateSyncEvent(action));

        var captured = Assert.Single(publisher.Published);
        var payload = Assert.IsType<OqtaneFrameworkEvent>(captured.Payload);
        Assert.Equal(2, payload.TenantId);
        Assert.Equal(5, payload.SiteId);
        Assert.Equal("Page", payload.EntityName);
        Assert.Equal(15, payload.EntityId);
        Assert.Equal(action, payload.Action);
        Assert.Equal(_now.UtcDateTime, payload.OccurredUtc);
        Assert.Equal(DateTimeKind.Utc, payload.OccurredUtc.Kind);
        Assert.Equal(2, captured.Alias!.TenantId);
        Assert.Equal(5, captured.Alias.SiteId);
        Assert.Contains(log.Entries, entry => entry.Message.Contains("Oqtane framework event published"));
    }

    [Theory]
    [InlineData("Refresh")]
    [InlineData("Reload")]
    [InlineData("Custom")]
    public void Subscriber_UnsupportedActions_AreIgnored(string action)
    {
        var (subscriber, publisher, _) = CreateSubscriber();

        subscriber.EntityChanged(CreateSyncEvent(action));

        Assert.Empty(publisher.Published);
    }

    [Fact]
    public void Subscriber_DisabledOptions_IgnoreAllEvents()
    {
        var (subscriber, publisher, _) = CreateSubscriber(new OqtaneEventsOptions { Enabled = false });

        subscriber.EntityChanged(CreateSyncEvent("Create"));
        subscriber.EntityChanged(CreateSyncEvent("Update"));

        Assert.Empty(publisher.Published);
    }

    [Fact]
    public void Subscriber_ActionAndEntityFilters_IgnoreExcludedEvents()
    {
        var options = new OqtaneEventsOptions
        {
            Actions = new[] { "Create", "Delete" },
            Entities = new[] { "Page" }
        };
        var (subscriber, publisher, _) = CreateSubscriber(options);

        subscriber.EntityChanged(CreateSyncEvent("Create"));
        subscriber.EntityChanged(CreateSyncEvent("Update"));
        subscriber.EntityChanged(CreateSyncEvent("Delete"));

        var user = CreateSyncEvent("Create");
        user.EntityName = "User";
        subscriber.EntityChanged(user);

        var pageModule = CreateSyncEvent("Delete");
        pageModule.EntityName = "PageModule";
        subscriber.EntityChanged(pageModule);

        Assert.Equal(2, publisher.Published.Count);
        Assert.All(publisher.Published, item => Assert.Equal("Page", Assert.IsType<OqtaneFrameworkEvent>(item.Payload).EntityName));
        Assert.Contains(publisher.Published, item => Assert.IsType<OqtaneFrameworkEvent>(item.Payload).Action == "Create");
        Assert.Contains(publisher.Published, item => Assert.IsType<OqtaneFrameworkEvent>(item.Payload).Action == "Delete");
    }

    [Fact]
    public void Options_FromConfiguration_DefaultsCaptureAllSupportedActionsAndEntities()
    {
        var options = OqtaneEventsOptions.FromConfiguration(new ConfigurationBuilder().Build());

        Assert.True(options.Enabled);
        foreach (var action in OqtaneEventsOptions.DefaultActions)
        {
            Assert.True(options.Allows("Page", action));
            Assert.True(options.Allows("UserSetting", action));
        }

        Assert.False(options.Allows("Page", "Refresh"));
    }

    [Fact]
    public void Options_FromConfiguration_AppliesActionEntityAndEnabledFilters()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["WebhookHub:OqtaneEvents:Enabled"] = "true",
                ["WebhookHub:OqtaneEvents:Actions:0"] = "Create",
                ["WebhookHub:OqtaneEvents:Actions:1"] = "Delete",
                ["WebhookHub:OqtaneEvents:Entities:0"] = "page",
                ["WebhookHub:OqtaneEvents:Entities:1"] = "PageModule"
            })
            .Build();

        var options = OqtaneEventsOptions.FromConfiguration(configuration);

        Assert.True(options.Allows("Page", "Create"));
        Assert.True(options.Allows("PageModule", "Delete"));
        Assert.False(options.Allows("Page", "Update"));
        Assert.False(options.Allows("User", "Create"));

        var disabled = OqtaneEventsOptions.FromConfiguration(new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["WebhookHub:OqtaneEvents:Enabled"] = "false"
            })
            .Build());
        Assert.False(disabled.Enabled);
        Assert.False(disabled.Allows("Page", "Create"));
    }

    [Fact]
    public void Options_FromConfiguration_AcceptsCommaAndSemicolonSeparatedValues()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["WebhookHub:OqtaneEvents:Actions"] = "Create, Update",
                ["WebhookHub:OqtaneEvents:Entities"] = "Page;PageModule"
            })
            .Build();

        var options = OqtaneEventsOptions.FromConfiguration(configuration);

        Assert.True(options.Allows("Page", "Update"));
        Assert.True(options.Allows("PageModule", "Create"));
        Assert.False(options.Allows("PageModule", "Delete"));
        Assert.False(options.Allows("User", "Update"));
    }

    [Fact]
    public void ServerStartup_RegistersCaptureOptionsAndEventRegistration()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["WebhookHub:OqtaneEvents:Enabled"] = "false"
            })
            .Build();
        var services = new ServiceCollection();
        services.AddSingleton<IConfigurationRoot>(configuration);
        new StudioElf.Module.WebhookHub.OqtaneEvents.Startup.ServerStartup().ConfigureServices(services);
        using var provider = services.BuildServiceProvider();

        var options = provider.GetRequiredService<OqtaneEventsOptions>();
        var registrations = provider.GetServices<WebhookEventRegistration>().ToList();

        Assert.False(options.Enabled);
        Assert.Contains(registrations, item => item.EventType == OqtaneFrameworkEventTypes.EventType);
    }

    [Fact]
    public void Subscriber_NullOrInvalidContext_IsIgnored()
    {
        var (subscriber, publisher, _) = CreateSubscriber();

        subscriber.EntityChanged(null!);
        subscriber.EntityChanged(CreateSyncEvent("Create", tenantId: 0));
        subscriber.EntityChanged(CreateSyncEvent("Create", tenantId: -1));
        subscriber.EntityChanged(CreateSyncEvent("Create", siteId: 0));
        subscriber.EntityChanged(CreateSyncEvent("Create", siteId: -1));

        var noEntity = CreateSyncEvent("Create");
        noEntity.EntityName = " ";
        subscriber.EntityChanged(noEntity);

        Assert.Empty(publisher.Published);
    }

    [Fact]
    public void Subscriber_PublisherFailure_IsLoggedAndNotPropagated()
    {
        var (subscriber, publisher, log) = CreateSubscriber();
        publisher.Failure = new InvalidOperationException("capture unavailable");

        var exception = Record.Exception(() => subscriber.EntityChanged(CreateSyncEvent("Create")));

        Assert.Null(exception);
        Assert.Contains(log.Entries, entry => entry.Message.Contains("could not be published"));
        Assert.DoesNotContain(log.Entries, entry => (entry.Exception?.Message ?? string.Empty).Contains("secret"));
    }

    [Fact]
    public void Payload_ContainsOnlyReferenceProperties()
    {
        var propertyNames = typeof(OqtaneFrameworkEvent)
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Select(property => property.Name)
            .OrderBy(name => name)
            .ToArray();

        Assert.Equal(
            new[] { "Action", "EntityId", "EntityName", "OccurredUtc", "SiteId", "TenantId" },
            propertyNames);
    }

    [Fact]
    public void Registration_IdentifiesEventTypeSchemaAndMetadata()
    {
        var registration = OqtaneFrameworkEventRegistration.Create();

        Assert.Equal("oqtane.framework.event", registration.EventType);
        Assert.Equal(1, registration.SchemaVersion);
        Assert.Equal(typeof(OqtaneFrameworkEvent), registration.EventClrType);
        Assert.Equal("StudioElf.Module.WebhookHub.OqtaneEvents", registration.Publisher);
        Assert.False(string.IsNullOrWhiteSpace(registration.DisplayName));
        Assert.False(string.IsNullOrWhiteSpace(registration.Description));
    }

    [Fact]
    public async Task Subscriber_WithRealHubCapture_PersistsEventAndMatchedDelivery()
    {
        var registry = new WebhookEventRegistry(new[] { OqtaneFrameworkEventRegistration.Create() });
        var eventRepository = new FakeWebhookEventRepository();
        var subscriptionRepository = new FakeWebhookSubscriptionRepository();
        var endpointRepository = new FakeWebhookEndpointRepository();
        var tenantManager = new FakeTenantManager();
        var log = new RecordingLogManager();
        var timeProvider = new FixedTimeProvider(_now);

        var endpoint = await endpointRepository.AddEndpointAsync(new Models.WebhookEndpoint
        {
            SiteId = 5,
            Name = "Receiver",
            Url = "https://receiver.example.com/webhooks/studioelf",
            IsEnabled = true,
            TimeoutSeconds = 30,
            ProtectedSecret = TestSigningSecret.Protected
        });

        await subscriptionRepository.AddSubscriptionAsync(new Models.WebhookSubscription
        {
            SiteId = 5,
            WebhookEndpointId = endpoint.WebhookEndpointId,
            EventType = OqtaneFrameworkEventTypes.EventType,
            IsEnabled = true
        });

        var matcher = new WebhookSubscriptionMatcher(subscriptionRepository, endpointRepository, timeProvider);
        var capture = new WebhookEventCaptureService(
            registry,
            eventRepository,
            matcher,
            new WebhookEventEnvelopeFactory(timeProvider),
            tenantManager,
            log);

        var services = new ServiceCollection();
        services.AddSingleton<ITenantManager>(tenantManager);
        services.AddSingleton<IWebhookEventPublisher>(capture);
        services.AddSingleton<ILogManager>(log);
        var provider = services.BuildServiceProvider();
        var subscriber = new OqtaneFrameworkEventSubscriber(
            provider.GetRequiredService<IServiceScopeFactory>(),
            new OqtaneEventsOptions());

        subscriber.EntityChanged(CreateSyncEvent("Update"));

        var capturedEvent = Assert.Single(eventRepository.Events);
        Assert.Equal(5, capturedEvent.SiteId);
        Assert.Equal("oqtane.framework.event", capturedEvent.EventType);
        using var document = JsonDocument.Parse(capturedEvent.Payload);
        Assert.Equal("Page", document.RootElement.GetProperty("entityName").GetString());
        Assert.Equal(15, document.RootElement.GetProperty("entityId").GetInt32());
        Assert.Equal("Update", document.RootElement.GetProperty("action").GetString());
        Assert.Equal(5, document.RootElement.GetProperty("siteId").GetInt32());
        Assert.Equal(2, document.RootElement.GetProperty("tenantId").GetInt32());

        var delivery = Assert.Single(eventRepository.Deliveries);
        Assert.Equal(capturedEvent.EventId, delivery.EventId);
        Assert.Equal(5, delivery.SiteId);
        Assert.Equal("https://receiver.example.com/webhooks/studioelf", delivery.DestinationUrl);
    }

    [Fact]
    public async Task EndToEnd_SubscriberCaptureSignedTransportAndReceiver_AcceptsEvent()
    {
        var registry = new WebhookEventRegistry(new[] { OqtaneFrameworkEventRegistration.Create() });
        var eventRepository = new FakeWebhookEventRepository();
        var subscriptionRepository = new FakeWebhookSubscriptionRepository();
        var endpointRepository = new FakeWebhookEndpointRepository();
        var tenantManager = new FakeTenantManager();
        var log = new RecordingLogManager();
        var timeProvider = new FixedTimeProvider(_now);

        var endpoint = await endpointRepository.AddEndpointAsync(new Models.WebhookEndpoint
        {
            SiteId = 5,
            Name = "Receiver",
            Url = "https://receiver.example.com/webhooks/studioelf",
            IsEnabled = true,
            TimeoutSeconds = 30,
            ProtectedSecret = TestSigningSecret.Protected
        });

        await subscriptionRepository.AddSubscriptionAsync(new Models.WebhookSubscription
        {
            SiteId = 5,
            WebhookEndpointId = endpoint.WebhookEndpointId,
            EventType = OqtaneFrameworkEventTypes.EventType,
            IsEnabled = true
        });

        var capture = new WebhookEventCaptureService(
            registry,
            eventRepository,
            new WebhookSubscriptionMatcher(subscriptionRepository, endpointRepository, timeProvider),
            new WebhookEventEnvelopeFactory(timeProvider),
            tenantManager,
            log);

        var services = new ServiceCollection();
        services.AddSingleton<ITenantManager>(tenantManager);
        services.AddSingleton<IWebhookEventPublisher>(capture);
        services.AddSingleton<ILogManager>(log);
        var provider = services.BuildServiceProvider();
        var subscriber = new OqtaneFrameworkEventSubscriber(
            provider.GetRequiredService<IServiceScopeFactory>(),
            new OqtaneEventsOptions());

        subscriber.EntityChanged(CreateSyncEvent("Update"));

        var capturedEvent = Assert.Single(eventRepository.Events);
        var capturedDelivery = Assert.Single(eventRepository.Deliveries);

        var receiverOptions = new ReceiverOptions { Secret = TestSecret, TimestampToleranceSeconds = 300, MaxRecords = 100 };
        var receiverStore = new WebhookExecutionStore(receiverOptions);
        var receiver = new WebhookExecutionProcessor(
            TestSecret,
            new InMemoryWebhookIdempotencyStore(),
            receiverStore,
            timeProvider,
            TimeSpan.FromMinutes(5));

        var handler = new ReceiverForwardingHandler(receiver);
        var transport = new WebhookHttpTransport(
            new FakeHttpClientFactory { Handler = handler },
            new FakeDestinationValidator(),
            timeProvider);

        var result = await transport.SendAsync(capturedEvent, capturedDelivery, 30, TestSecret);

        Assert.True(result.Succeeded);
        Assert.Equal(200, result.StatusCode);

        var outcome = Assert.Single(handler.Outcomes);
        Assert.Equal(200, outcome.StatusCode);
        Assert.Equal("Accepted", outcome.Status);

        var record = Assert.Single(receiverStore.GetRecent(10));
        Assert.Equal("oqtane.framework.event", record.EventType);
        Assert.Equal(5, record.SiteId);
        Assert.Equal("Page", record.EntityName);
        Assert.Equal(15, record.EntityId);
        Assert.Equal("Update", record.Action);
        Assert.Equal("Valid", record.Verification);
        Assert.Equal("Accepted", record.Execution);
    }

    [Fact]
    public async Task Receiver_AcceptedEventIsRecordedAndDuplicateIsAcknowledgedWithoutDuplicateExecution()
    {
        var (processor, store, _) = CreateReceiver();
        var eventId = Guid.NewGuid();
        var body = CreateEnvelope(eventId);
        var headers = SignHeaders(body, TestSecret, _now);

        var first = await processor.ProcessAsync(body, headers);
        var second = await processor.ProcessAsync(body, headers);

        Assert.Equal(200, first.StatusCode);
        Assert.Equal("Accepted", first.Status);
        Assert.Equal(eventId, first.EventId);
        Assert.Equal("oqtane.framework.event", first.EventType);

        Assert.Equal(200, second.StatusCode);
        Assert.Equal("Duplicate", second.Status);

        var metrics = store.GetMetrics();
        Assert.Equal(2, metrics.TotalReceived);
        Assert.Equal(1, metrics.SuccessfulExecutions);
        Assert.Equal(0, metrics.RejectedRequests);
        Assert.Equal(1, metrics.DuplicateRequests);

        var record = Assert.Single(store.GetRecent(10));
        Assert.Equal(eventId, record.EventId);
        Assert.Equal(1, record.TenantId);
        Assert.Equal(5, record.SiteId);
        Assert.Equal("Page", record.EntityName);
        Assert.Equal(15, record.EntityId);
        Assert.Equal("Update", record.Action);
        Assert.Equal("Valid", record.Verification);
        Assert.Equal("Accepted", record.Execution);
    }

    [Fact]
    public async Task Receiver_InvalidSignatureReturnsUnauthorizedAndRecordsRejectionWithoutSecrets()
    {
        var (processor, store, _) = CreateReceiver();
        var body = CreateEnvelope(Guid.NewGuid());
        var headers = SignHeaders(body, TestSecret, _now);
        body[0] = (byte)' ';

        var outcome = await processor.ProcessAsync(body, headers);

        Assert.Equal(401, outcome.StatusCode);
        Assert.Equal("Unauthorized", outcome.Status);
        var record = Assert.Single(store.GetRecent(10));
        Assert.Equal("Invalid signature", record.Verification);
        Assert.Equal("Rejected", record.Execution);
        Assert.DoesNotContain(TestSecret, record.Message);
        Assert.DoesNotContain(headers[WebhookSignature.SignatureHeader], record.Message);
        Assert.Equal(1, store.GetMetrics().RejectedRequests);
        Assert.Equal(0, store.GetMetrics().SuccessfulExecutions);
    }

    [Fact]
    public async Task Receiver_StaleTimestampReturnsUnauthorizedAndRecordsRejection()
    {
        var (processor, store, _) = CreateReceiver();
        var body = CreateEnvelope(Guid.NewGuid());
        var headers = SignHeaders(body, TestSecret, _now.AddMinutes(-10));

        var outcome = await processor.ProcessAsync(body, headers);

        Assert.Equal(401, outcome.StatusCode);
        var record = Assert.Single(store.GetRecent(10));
        Assert.Equal("Timestamp out of tolerance", record.Verification);
        Assert.Equal("Rejected", record.Execution);
    }

    [Fact]
    public async Task Receiver_MissingHeadersReturnsBadRequest()
    {
        var (processor, store, _) = CreateReceiver();

        var outcome = await processor.ProcessAsync(CreateEnvelope(Guid.NewGuid()), new Dictionary<string, string>());

        Assert.Equal(400, outcome.StatusCode);
        Assert.Equal("BadRequest", outcome.Status);
        var record = Assert.Single(store.GetRecent(10));
        Assert.Equal("Malformed", record.Verification);
        Assert.Equal("Rejected", record.Execution);
    }

    [Fact]
    public async Task Receiver_InvalidPayloadWithValidSignatureReturnsBadRequest()
    {
        var (processor, store, _) = CreateReceiver();
        var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new
        {
            eventId = Guid.NewGuid(),
            eventType = "oqtane.framework.event",
            payload = new { tenantId = 1 }
        }));
        var headers = SignHeaders(body, TestSecret, _now);

        var outcome = await processor.ProcessAsync(body, headers);

        Assert.Equal(400, outcome.StatusCode);
        var record = Assert.Single(store.GetRecent(10));
        Assert.Equal("Valid", record.Verification);
        Assert.Equal("Rejected", record.Execution);
        Assert.Equal(1, store.GetMetrics().RejectedRequests);
    }

    [Fact]
    public async Task Receiver_AcceptsHubDiagnosticTestEvent()
    {
        var (processor, store, _) = CreateReceiver();
        var eventId = Guid.NewGuid();
        var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new
        {
            eventId,
            eventType = WebhookExecutionProcessor.DiagnosticEventType,
            occurredUtc = _now.UtcDateTime,
            siteId = 5,
            moduleId = (int?)null,
            schemaVersion = 1,
            payload = new
            {
                test = true,
                message = "Diagnostic test request from StudioElf Webhook Hub."
            }
        }));
        var headers = SignHeaders(body, TestSecret, _now);

        var outcome = await processor.ProcessAsync(body, headers);

        Assert.Equal(200, outcome.StatusCode);
        Assert.Equal("Accepted", outcome.Status);
        Assert.Equal(eventId, outcome.EventId);
        Assert.Equal(WebhookExecutionProcessor.DiagnosticEventType, outcome.EventType);
        Assert.Contains("Diagnostic test", outcome.Message);

        var record = Assert.Single(store.GetRecent(10));
        Assert.Equal(WebhookExecutionProcessor.DiagnosticEventType, record.EventType);
        Assert.Equal(5, record.SiteId);
        Assert.Equal("Valid", record.Verification);
        Assert.Equal("Accepted", record.Execution);
        Assert.Null(record.EntityName);
        Assert.Equal(1, store.GetMetrics().SuccessfulExecutions);
        Assert.Equal(0, store.GetMetrics().RejectedRequests);
    }

    [Fact]
    public async Task Receiver_DiagnosticTestEventWithoutTestFlagIsRejected()
    {
        var (processor, store, _) = CreateReceiver();
        var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new
        {
            eventId = Guid.NewGuid(),
            eventType = WebhookExecutionProcessor.DiagnosticEventType,
            occurredUtc = _now.UtcDateTime,
            siteId = 5,
            schemaVersion = 1,
            payload = new { message = "Not a diagnostic test." }
        }));

        var outcome = await processor.ProcessAsync(body, SignHeaders(body, TestSecret, _now));

        Assert.Equal(400, outcome.StatusCode);
        var record = Assert.Single(store.GetRecent(10));
        Assert.Equal("Valid", record.Verification);
        Assert.Equal("Rejected", record.Execution);
        Assert.Equal(1, store.GetMetrics().RejectedRequests);
    }

    [Fact]
    public async Task Receiver_DashboardAndDetailHtml_EscapeContentAndDoNotExposeSecret()
    {
        var (processor, store, options) = CreateReceiver();
        var eventId = Guid.NewGuid();
        var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new
        {
            eventId,
            eventType = "oqtane.framework.event",
            occurredUtc = _now.UtcDateTime,
            siteId = 5,
            schemaVersion = 1,
            payload = new
            {
                tenantId = 1,
                siteId = 5,
                entityName = "<script>alert(1)</script>",
                entityId = 15,
                action = "Update",
                occurredUtc = _now.UtcDateTime
            }
        }));
        await processor.ProcessAsync(body, SignHeaders(body, TestSecret, _now));

        var record = Assert.Single(store.GetRecent(10));
        var dashboard = ReceiverHtml.RenderDashboard(store, options);
        var detail = ReceiverHtml.RenderDetail(record);

        Assert.Contains("StudioElf Event Receiver", dashboard);
        Assert.Contains(eventId.ToString(), dashboard);
        Assert.Contains("Successful executions", dashboard);
        Assert.DoesNotContain(TestSecret, dashboard);
        Assert.DoesNotContain("<script>alert(1)</script>", dashboard);
        Assert.Contains("&lt;script&gt;alert(1)&lt;/script&gt;", dashboard);
        Assert.Contains(eventId.ToString(), detail);
        Assert.Contains("Update", detail);
        Assert.DoesNotContain(TestSecret, detail);
        Assert.DoesNotContain("<script>alert(1)</script>", detail);
    }

    private static (WebhookExecutionProcessor Processor, WebhookExecutionStore Store, ReceiverOptions Options) CreateReceiver()
    {
        var options = new ReceiverOptions { Secret = TestSecret, TimestampToleranceSeconds = 300, MaxRecords = 100 };
        var store = new WebhookExecutionStore(options);
        var processor = new WebhookExecutionProcessor(
            TestSecret,
            new InMemoryWebhookIdempotencyStore(),
            store,
            new FixedTimeProvider(_now),
            TimeSpan.FromMinutes(5));
        return (processor, store, options);
    }

    private static byte[] CreateEnvelope(Guid eventId)
    {
        return Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new
        {
            eventId,
            eventType = "oqtane.framework.event",
            occurredUtc = _now.UtcDateTime,
            siteId = 5,
            moduleId = (int?)null,
            schemaVersion = 1,
            payload = new
            {
                tenantId = 1,
                siteId = 5,
                entityName = "Page",
                entityId = 15,
                action = "Update",
                occurredUtc = _now.UtcDateTime
            }
        }));
    }

    private static Dictionary<string, string> SignHeaders(byte[] body, string secret, DateTimeOffset signedAt)
    {
        var timestamp = signedAt.ToUnixTimeSeconds();
        return new Dictionary<string, string>
        {
            [WebhookSignature.EventIdHeader] = Guid.NewGuid().ToString(),
            [WebhookSignature.TimestampHeader] = timestamp.ToString(System.Globalization.CultureInfo.InvariantCulture),
            [WebhookSignature.SignatureHeader] = WebhookSignature.CreateSignatureHeader(body, secret, timestamp)
        };
    }

    private sealed class ReceiverForwardingHandler : HttpMessageHandler
    {
        private readonly WebhookExecutionProcessor _receiver;

        public ReceiverForwardingHandler(WebhookExecutionProcessor receiver)
        {
            _receiver = receiver;
        }

        public List<WebhookProcessingOutcome> Outcomes { get; } = new();

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = await request.Content!.ReadAsByteArrayAsync(cancellationToken);
            var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var header in request.Headers)
            {
                headers[header.Key] = string.Join(",", header.Value);
            }

            var outcome = await _receiver.ProcessAsync(body, headers, cancellationToken);
            Outcomes.Add(outcome);
            return new HttpResponseMessage((HttpStatusCode)outcome.StatusCode);
        }
    }
}
