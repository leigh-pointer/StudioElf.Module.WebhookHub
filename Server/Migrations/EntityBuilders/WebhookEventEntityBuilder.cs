using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Microsoft.EntityFrameworkCore.Migrations.Operations.Builders;
using Oqtane.Databases.Interfaces;
using Oqtane.Migrations;
using Oqtane.Migrations.EntityBuilders;

namespace StudioElf.Module.WebhookHub.Migrations.EntityBuilders
{
    public class WebhookEventEntityBuilder : AuditableBaseEntityBuilder<WebhookEventEntityBuilder>
    {
        private const string _entityTableName = "StudioElfWebhookHubEvent";
        private readonly PrimaryKey<WebhookEventEntityBuilder> _primaryKey = new("PK_StudioElfWebhookHubEvent", x => x.WebhookEventId);

        public WebhookEventEntityBuilder(MigrationBuilder migrationBuilder, IDatabase database) : base(migrationBuilder, database)
        {
            EntityTableName = _entityTableName;
            PrimaryKey = _primaryKey;
        }

        protected override WebhookEventEntityBuilder BuildTable(ColumnsBuilder table)
        {
            WebhookEventId = AddAutoIncrementColumn(table, "WebhookEventId");
            EventId = AddGuidColumn(table, "EventId");
            EventType = AddStringColumn(table, "EventType", 200);
            OccurredUtc = AddDateTimeColumn(table, "OccurredUtc");
            SiteId = AddIntegerColumn(table, "SiteId");
            ModuleId = AddIntegerColumn(table, "ModuleId", true);
            SchemaVersion = AddIntegerColumn(table, "SchemaVersion");
            Payload = AddMaxStringColumn(table, "Payload");
            AddAuditableColumns(table);
            return this;
        }

        public OperationBuilder<AddColumnOperation> WebhookEventId { get; set; }
        public OperationBuilder<AddColumnOperation> EventId { get; set; }
        public OperationBuilder<AddColumnOperation> EventType { get; set; }
        public OperationBuilder<AddColumnOperation> OccurredUtc { get; set; }
        public OperationBuilder<AddColumnOperation> SiteId { get; set; }
        public OperationBuilder<AddColumnOperation> ModuleId { get; set; }
        public OperationBuilder<AddColumnOperation> SchemaVersion { get; set; }
        public OperationBuilder<AddColumnOperation> Payload { get; set; }
    }
}
