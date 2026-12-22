using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Oqtane.Databases.Interfaces;
using Oqtane.Migrations;
using StudioElf.Module.WebhookHub.Migrations.EntityBuilders;
using StudioElf.Module.WebhookHub.Repository;

namespace StudioElf.Module.WebhookHub.Migrations
{
    [DbContext(typeof(WebhookHubContext))]
    [Migration("StudioElf.Module.WebhookHub.01.00.00.03")]
    public class AddEndpointSecurityAndDiagnostics : MultiDatabaseMigration
    {
        public AddEndpointSecurityAndDiagnostics(IDatabase database) : base(database)
        {
        }

        protected override void Up(MigrationBuilder migrationBuilder)
        {
            new WebhookEndpointEntityBuilder(migrationBuilder, ActiveDatabase)
                .AddMaxStringColumn("ProtectedSecret", true);

            new WebhookDeliveryEntityBuilder(migrationBuilder, ActiveDatabase)
                .AddStringColumn("LastFailureCategory", 50, true);

            new WebhookDeliveryAttemptEntityBuilder(migrationBuilder, ActiveDatabase)
                .AddStringColumn("FailureCategory", 50, true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            new WebhookDeliveryAttemptEntityBuilder(migrationBuilder, ActiveDatabase)
                .DropColumn("FailureCategory");

            new WebhookDeliveryEntityBuilder(migrationBuilder, ActiveDatabase)
                .DropColumn("LastFailureCategory");

            new WebhookEndpointEntityBuilder(migrationBuilder, ActiveDatabase)
                .DropColumn("ProtectedSecret");
        }
    }
}
