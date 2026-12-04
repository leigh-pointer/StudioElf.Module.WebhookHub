using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Oqtane.Databases.Interfaces;
using Oqtane.Migrations;
using StudioElf.Module.WebhookHub.Migrations.EntityBuilders;
using StudioElf.Module.WebhookHub.Repository;

namespace StudioElf.Module.WebhookHub.Migrations
{
    [DbContext(typeof(WebhookHubContext))]
    [Migration("StudioElf.Module.WebhookHub.01.00.00.01")]
    public class AddEventTable : MultiDatabaseMigration
    {
        public AddEventTable(IDatabase database) : base(database)
        {
        }

        protected override void Up(MigrationBuilder migrationBuilder)
        {
            var entityBuilder = new WebhookEventEntityBuilder(migrationBuilder, ActiveDatabase);
            entityBuilder.Create();
            entityBuilder.AddIndex("IX_StudioElfWebhookHubEvent_EventId", "EventId", true);
            entityBuilder.AddIndex("IX_StudioElfWebhookHubEvent_SiteId", "SiteId");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            var entityBuilder = new WebhookEventEntityBuilder(migrationBuilder, ActiveDatabase);
            entityBuilder.Drop();
        }
    }
}
