using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Microsoft.EntityFrameworkCore.Migrations.Operations.Builders;
using Oqtane.Databases.Interfaces;
using Oqtane.Migrations;
using Oqtane.Migrations.EntityBuilders;

namespace StudioElf.Module.WebhookHub.Migrations.EntityBuilders
{
    public class WebhookDeliveryEntityBuilder : AuditableBaseEntityBuilder<WebhookDeliveryEntityBuilder>
    {
        private const string _entityTableName = "StudioElfWebhookHubDelivery";
        private readonly PrimaryKey<WebhookDeliveryEntityBuilder> _primaryKey = new("PK_StudioElfWebhookHubDelivery", x => x.WebhookDeliveryId);

        public WebhookDeliveryEntityBuilder(MigrationBuilder migrationBuilder, IDatabase database) : base(migrationBuilder, database)
        {
            EntityTableName = _entityTableName;
            PrimaryKey = _primaryKey;
        }

        protected override WebhookDeliveryEntityBuilder BuildTable(ColumnsBuilder table)
        {
            WebhookDeliveryId = AddAutoIncrementColumn(table, "WebhookDeliveryId");
            SiteId = AddIntegerColumn(table, "SiteId");
            EventId = AddGuidColumn(table, "EventId");
            WebhookSubscriptionId = AddIntegerColumn(table, "WebhookSubscriptionId");
            DestinationUrl = AddStringColumn(table, "DestinationUrl", 2000);
            Status = AddIntegerColumn(table, "Status");
            AttemptCount = AddIntegerColumn(table, "AttemptCount");
            NextAttemptUtc = AddDateTimeColumn(table, "NextAttemptUtc");
            LastAttemptUtc = AddDateTimeColumn(table, "LastAttemptUtc", true);
            CompletedUtc = AddDateTimeColumn(table, "CompletedUtc", true);
            LeaseUntilUtc = AddDateTimeColumn(table, "LeaseUntilUtc", true);
            LeaseId = AddGuidColumn(table, "LeaseId", true);
            LastStatusCode = AddIntegerColumn(table, "LastStatusCode", true);
            LastError = AddMaxStringColumn(table, "LastError", true);
            AddAuditableColumns(table);
            return this;
        }

        public OperationBuilder<AddColumnOperation> WebhookDeliveryId { get; set; }
        public OperationBuilder<AddColumnOperation> SiteId { get; set; }
        public OperationBuilder<AddColumnOperation> EventId { get; set; }
        public OperationBuilder<AddColumnOperation> WebhookSubscriptionId { get; set; }
        public OperationBuilder<AddColumnOperation> DestinationUrl { get; set; }
        public OperationBuilder<AddColumnOperation> Status { get; set; }
        public OperationBuilder<AddColumnOperation> AttemptCount { get; set; }
        public OperationBuilder<AddColumnOperation> NextAttemptUtc { get; set; }
        public OperationBuilder<AddColumnOperation> LastAttemptUtc { get; set; }
        public OperationBuilder<AddColumnOperation> CompletedUtc { get; set; }
        public OperationBuilder<AddColumnOperation> LeaseUntilUtc { get; set; }
        public OperationBuilder<AddColumnOperation> LeaseId { get; set; }
        public OperationBuilder<AddColumnOperation> LastStatusCode { get; set; }
        public OperationBuilder<AddColumnOperation> LastError { get; set; }
    }
}
