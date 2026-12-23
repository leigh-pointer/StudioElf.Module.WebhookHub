using StudioElf.Module.WebhookHubExamples.Receiver;
using StudioElf.WebhookHub.EventReceiver;

var builder = WebApplication.CreateBuilder(args);

var options = builder.Configuration.GetSection(ReceiverOptions.SectionName).Get<ReceiverOptions>() ?? new ReceiverOptions();
if (string.IsNullOrWhiteSpace(options.Secret))
{
    throw new InvalidOperationException(
        "WebhookReceiver:Secret is not configured. Set the WebhookReceiver__Secret environment variable or user secret to the endpoint signing secret.");
}

builder.Services.AddSingleton(options);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<WebhookExecutionStore>();
builder.Services.AddSingleton<IWebhookIdempotencyStore, InMemoryWebhookIdempotencyStore>();
builder.Services.AddSingleton(sp => new WebhookExecutionProcessor(
    options.Secret,
    sp.GetRequiredService<IWebhookIdempotencyStore>(),
    sp.GetRequiredService<WebhookExecutionStore>(),
    sp.GetRequiredService<TimeProvider>(),
    TimeSpan.FromSeconds(Math.Max(1, options.TimestampToleranceSeconds))));

var app = builder.Build();

app.MapGet("/", (WebhookExecutionStore store) =>
    Results.Content(ReceiverHtml.RenderDashboard(store, options), "text/html; charset=utf-8"));

app.MapGet("/executions/{id:long}", (long id, WebhookExecutionStore store) =>
{
    var record = store.GetById(id);
    return record == null
        ? Results.NotFound()
        : Results.Content(ReceiverHtml.RenderDetail(record), "text/html; charset=utf-8");
});

app.MapPost("/webhooks/studioelf", async (HttpRequest request, WebhookExecutionProcessor processor, CancellationToken cancellationToken) =>
{
    using var buffer = new MemoryStream();
    await request.Body.CopyToAsync(buffer, cancellationToken);
    var body = buffer.ToArray();

    var headers = request.Headers.ToDictionary(
        header => header.Key,
        header => header.Value.ToString(),
        StringComparer.OrdinalIgnoreCase);

    var outcome = await processor.ProcessAsync(body, headers, cancellationToken);

    app.Logger.LogInformation(
        "Webhook request processed {Status} {StatusCode} {EventId}",
        outcome.Status,
        outcome.StatusCode,
        outcome.EventId);

    return Results.Json(
        new
        {
            status = outcome.Status,
            eventId = outcome.EventId,
            eventType = outcome.EventType,
            message = outcome.Message
        },
        statusCode: outcome.StatusCode);
});

app.Run();
