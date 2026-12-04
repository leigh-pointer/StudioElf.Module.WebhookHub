using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Oqtane.Databases.Interfaces;
using Oqtane.Migrations;
using StudioElf.Module.WebhookHub.Migrations.EntityBuilders;
using StudioElf.Module.WebhookHub.Repository;

namespace StudioElf.Module.WebhookHub.Migrations
{
    [DbContext(typeof(WebhookHubContext))]
    [Migration("StudioElf.Module.WebhookHub.01.00.00.02")]
    public class AddDeliveryModel : MultiDatabaseMigration
    {
        public AddDeliveryModel(IDatabase database) : base(database)
        {
        }

        protected override void Up(MigrationBuilder migrationBuilder)
        {
            var endpointBuilder = new WebhookEndpointEntityBuilder(migrationBuilder, ActiveDatabase);
            endpointBuilder.Create();
            endpointBuilder.AddIndex("IX_StudioElfWebhookHubEndpoint_SiteId", "SiteId");

            var subscriptionBuilder = new WebhookSubscriptionEntityBuilder(migrationBuilder, ActiveDatabase);
            subscriptionBuilder.Create();
            subscriptionBuilder.AddIndex("IX_StudioElfWebhookHubSubscription_SiteEndpointEventType", new[] { "SiteId", "WebhookEndpointId", "EventType" }, true);
            subscriptionBuilder.AddIndex("IX_StudioElfWebhookHubSubscription_SiteEventType", new[] { "SiteId", "EventType" });

            var deliveryBuilder = new WebhookDeliveryEntityBuilder(migrationBuilder, ActiveDatabase);
            deliveryBuilder.Create();
            deliveryBuilder.AddIndex("IX_StudioElfWebhookHubDelivery_EventIdSubscriptionId", new[] { "EventId", "WebhookSubscriptionId" }, true);
            deliveryBuilder.AddIndex("IX_StudioElfWebhookHubDelivery_StatusNextAttemptUtc", new[] { "Status", "NextAttemptUtc" });
            deliveryBuilder.AddIndex("IX_StudioElfWebhookHubDelivery_SiteId", "SiteId");

            var attemptBuilder = new WebhookDeliveryAttemptEntityBuilder(migrationBuilder, ActiveDatabase);
            attemptBuilder.Create();
            attemptBuilder.AddIndex("IX_StudioElfWebhookHubDeliveryAttempt_WebhookDeliveryId", "WebhookDeliveryId");
            attemptBuilder.AddIndex("IX_StudioElfWebhookHubDeliveryAttempt_SiteDelivery", new[] { "SiteId", "WebhookDeliveryId" });
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            new WebhookDeliveryAttemptEntityBuilder(migrationBuilder, ActiveDatabase).Drop();
            new WebhookDeliveryEntityBuilder(migrationBuilder, ActiveDatabase).Drop();
            new WebhookSubscriptionEntityBuilder(migrationBuilder, ActiveDatabase).Drop();
            new WebhookEndpointEntityBuilder(migrationBuilder, ActiveDatabase).Drop();
        }
    }
}
