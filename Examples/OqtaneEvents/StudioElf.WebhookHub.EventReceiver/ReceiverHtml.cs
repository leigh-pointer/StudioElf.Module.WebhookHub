using System.Globalization;
using System.Net;
using System.Text;

namespace StudioElf.WebhookHub.EventReceiver
{
    public static class ReceiverHtml
    {
        private const string Style = """
            <style>
              :root { color-scheme: light; }
              body { margin: 0; font-family: Segoe UI, system-ui, -apple-system, sans-serif; background: #f4f6f8; color: #1f2933; }
              header { background: #14324d; color: #fff; padding: 1rem 1.5rem; }
              header h1 { margin: 0; font-size: 1.25rem; }
              header p { margin: 0.25rem 0 0; opacity: 0.85; font-size: 0.9rem; }
              main { max-width: 1180px; margin: 0 auto; padding: 1.25rem; }
              .cards { display: grid; grid-template-columns: repeat(auto-fit, minmax(160px, 1fr)); gap: 0.75rem; margin-bottom: 1rem; }
              .card { background: #fff; border: 1px solid #d9e2ec; border-radius: 0.5rem; padding: 0.85rem 1rem; }
              .card .label { font-size: 0.75rem; text-transform: uppercase; letter-spacing: 0.04em; color: #52606d; }
              .card .value { font-size: 1.5rem; font-weight: 600; margin-top: 0.25rem; }
              section { background: #fff; border: 1px solid #d9e2ec; border-radius: 0.5rem; padding: 1rem; margin-bottom: 1rem; }
              section h2 { font-size: 1rem; margin: 0 0 0.75rem; }
              .table-wrap { overflow-x: auto; }
              table { border-collapse: collapse; width: 100%; font-size: 0.875rem; }
              th, td { text-align: left; padding: 0.5rem 0.6rem; border-bottom: 1px solid #e4e7eb; vertical-align: top; }
              th { color: #52606d; font-weight: 600; white-space: nowrap; }
              .mono { font-family: ui-monospace, SFMono-Regular, Menlo, Consolas, monospace; font-size: 0.8rem; word-break: break-all; }
              .badge { display: inline-block; padding: 0.1rem 0.45rem; border-radius: 999px; font-size: 0.75rem; font-weight: 600; }
              .ok { background: #def7ec; color: #03543f; }
              .bad { background: #fde8e8; color: #9b1c1c; }
              .muted { color: #52606d; }
              a { color: #1f6feb; text-decoration: none; }
              a:hover { text-decoration: underline; }
              .detail-grid { display: grid; grid-template-columns: minmax(140px, 220px) 1fr; gap: 0.35rem 1rem; font-size: 0.9rem; }
              .detail-grid dt { color: #52606d; }
              .detail-grid dd { margin: 0; word-break: break-word; }
              @media (max-width: 640px) { main { padding: 0.75rem; } .detail-grid { grid-template-columns: 1fr; } }
            </style>
            """;

        public static string RenderDashboard(WebhookExecutionStore store, ReceiverOptions options)
        {
            var metrics = store.GetMetrics();
            var records = store.GetRecent(100);
            var builder = new StringBuilder();

            builder.Append("<!DOCTYPE html><html lang=\"en\"><head><meta charset=\"utf-8\" />");
            builder.Append("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\" />");
            builder.Append("<title>StudioElf Event Receiver</title>");
            builder.Append(Style);
            builder.Append("</head><body>");
            builder.Append("<header><h1>StudioElf Event Receiver</h1>");
            builder.Append("<p>Oqtane framework events delivered by StudioElf Webhook Hub</p></header><main>");

            builder.Append("<div class=\"cards\">");
            builder.Append(Card("Receiver status", "Running"));
            builder.Append(Card("Signing secret", string.IsNullOrWhiteSpace(options.Secret) ? "Not configured" : "Configured"));
            builder.Append(Card("Timestamp tolerance", Math.Max(1, options.TimestampToleranceSeconds) + " s"));
            builder.Append(Card("Total received", metrics.TotalReceived.ToString(CultureInfo.InvariantCulture)));
            builder.Append(Card("Successful executions", metrics.SuccessfulExecutions.ToString(CultureInfo.InvariantCulture)));
            builder.Append(Card("Rejected requests", metrics.RejectedRequests.ToString(CultureInfo.InvariantCulture)));
            builder.Append(Card("Duplicate requests", metrics.DuplicateRequests.ToString(CultureInfo.InvariantCulture)));
            builder.Append("</div>");

            builder.Append("<section><h2>Recent execution history</h2>");
            if (records.Count == 0)
            {
                builder.Append("<p class=\"muted\">No requests received yet.</p>");
            }
            else
            {
                builder.Append("<div class=\"table-wrap\"><table><thead><tr>");
                builder.Append("<th>Received (UTC)</th><th>Event ID</th><th>Event type</th><th>Site ID</th><th>Entity</th><th>Action</th><th>Verification</th><th>Execution</th><th></th>");
                builder.Append("</tr></thead><tbody>");
                foreach (var record in records)
                {
                    builder.Append("<tr>");
                    builder.Append("<td class=\"mono\">").Append(Encode(FormatUtc(record.ReceivedUtc.UtcDateTime))).Append("</td>");
                    builder.Append("<td class=\"mono\">").Append(Encode(record.EventId?.ToString() ?? "-")).Append("</td>");
                    builder.Append("<td>").Append(Encode(record.EventType ?? "-")).Append("</td>");
                    builder.Append("<td>").Append(Encode(record.SiteId?.ToString(CultureInfo.InvariantCulture) ?? "-")).Append("</td>");
                    builder.Append("<td>").Append(Encode(FormatEntity(record))).Append("</td>");
                    builder.Append("<td>").Append(Encode(record.Action ?? "-")).Append("</td>");
                    builder.Append("<td>").Append(Badge(record.Verification, record.Verification == "Valid")).Append("</td>");
                    builder.Append("<td>").Append(Badge(record.Execution, record.Execution == "Accepted")).Append("</td>");
                    builder.Append("<td><a href=\"/executions/").Append(record.Id.ToString(CultureInfo.InvariantCulture)).Append("\">Detail</a></td>");
                    builder.Append("</tr>");
                }
                builder.Append("</tbody></table></div>");
            }
            builder.Append("</section>");

            builder.Append("<p class=\"muted\">Receives requests at <span class=\"mono\">POST /webhooks/studioelf</span>. ")
                .Append("Execution history is held in memory for this demonstration and is cleared on restart.</p>");
            builder.Append("</main></body></html>");
            return builder.ToString();
        }

        public static string RenderDetail(WebhookExecutionRecord record)
        {
            var builder = new StringBuilder();
            builder.Append("<!DOCTYPE html><html lang=\"en\"><head><meta charset=\"utf-8\" />");
            builder.Append("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\" />");
            builder.Append("<title>Execution Detail - StudioElf Event Receiver</title>");
            builder.Append(Style);
            builder.Append("</head><body><header><h1>Execution Detail</h1>");
            builder.Append("<p><a style=\"color:#fff\" href=\"/\">Back to receiver history</a></p></header><main>");
            builder.Append("<section><h2>Execution ").Append(record.Id.ToString(CultureInfo.InvariantCulture)).Append("</h2><dl class=\"detail-grid\">");
            AppendField(builder, "Received (UTC)", FormatUtc(record.ReceivedUtc.UtcDateTime));
            AppendField(builder, "Event ID", record.EventId?.ToString() ?? "-");
            AppendField(builder, "Event type", record.EventType ?? "-");
            AppendField(builder, "Tenant ID", record.TenantId?.ToString(CultureInfo.InvariantCulture) ?? "-");
            AppendField(builder, "Site ID", record.SiteId?.ToString(CultureInfo.InvariantCulture) ?? "-");
            AppendField(builder, "Entity", FormatEntity(record));
            AppendField(builder, "Action", record.Action ?? "-");
            AppendField(builder, "Occurred (UTC)", record.OccurredUtc.HasValue ? FormatUtc(record.OccurredUtc.Value) : "-");
            AppendField(builder, "Verification", record.Verification);
            AppendField(builder, "Execution", record.Execution);
            AppendField(builder, "HTTP status", record.HttpStatusCode.ToString(CultureInfo.InvariantCulture));
            AppendField(builder, "Message", record.Message);
            builder.Append("</dl></section></main></body></html>");
            return builder.ToString();
        }

        private static void AppendField(StringBuilder builder, string label, string value)
        {
            builder.Append("<dt>").Append(Encode(label)).Append("</dt><dd>").Append(Encode(value)).Append("</dd>");
        }

        private static string Card(string label, string value)
        {
            return "<div class=\"card\"><div class=\"label\">" + Encode(label) + "</div><div class=\"value\">" + Encode(value) + "</div></div>";
        }

        private static string Badge(string text, bool success)
        {
            return "<span class=\"badge " + (success ? "ok" : "bad") + "\">" + Encode(text) + "</span>";
        }

        private static string FormatEntity(WebhookExecutionRecord record)
        {
            if (string.IsNullOrWhiteSpace(record.EntityName))
            {
                return "-";
            }

            return record.EntityId.HasValue
                ? record.EntityName + " #" + record.EntityId.Value.ToString(CultureInfo.InvariantCulture)
                : record.EntityName;
        }

        private static string FormatUtc(DateTime value)
        {
            return value.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + " UTC";
        }

        private static string Encode(string value)
        {
            return WebUtility.HtmlEncode(value ?? string.Empty);
        }
    }
}
