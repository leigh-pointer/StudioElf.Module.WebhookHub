using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Microsoft.EntityFrameworkCore.Migrations.Operations.Builders;
using Oqtane.Databases.Interfaces;
using Oqtane.Migrations;
using Oqtane.Migrations.EntityBuilders;

namespace StudioElf.Module.WebhookHub.Migrations.EntityBuilders
{
    public class WebhookDeliveryAttemptEntityBuilder : AuditableBaseEntityBuilder<WebhookDeliveryAttemptEntityBuilder>
    {
        private const string _entityTableName = "StudioElfWebhookHubDeliveryAttempt";
        private readonly PrimaryKey<WebhookDeliveryAttemptEntityBuilder> _primaryKey = new("PK_StudioElfWebhookHubDeliveryAttempt", x => x.WebhookDeliveryAttemptId);
        private readonly ForeignKey<WebhookDeliveryAttemptEntityBuilder> _deliveryForeignKey = new("FK_StudioElfWebhookHubDeliveryAttempt_Delivery", x => x.WebhookDeliveryId, "StudioElfWebhookHubDelivery", "WebhookDeliveryId", ReferentialAction.Cascade);

        public WebhookDeliveryAttemptEntityBuilder(MigrationBuilder migrationBuilder, IDatabase database) : base(migrationBuilder, database)
        {
            EntityTableName = _entityTableName;
            PrimaryKey = _primaryKey;
            ForeignKeys.Add(_deliveryForeignKey);
        }

        protected override WebhookDeliveryAttemptEntityBuilder BuildTable(ColumnsBuilder table)
        {
            WebhookDeliveryAttemptId = AddAutoIncrementColumn(table, "WebhookDeliveryAttemptId");
            SiteId = AddIntegerColumn(table, "SiteId");
            WebhookDeliveryId = AddIntegerColumn(table, "WebhookDeliveryId");
            AttemptNumber = AddIntegerColumn(table, "AttemptNumber");
            StartedUtc = AddDateTimeColumn(table, "StartedUtc");
            CompletedUtc = AddDateTimeColumn(table, "CompletedUtc", true);
            DurationMilliseconds = AddIntegerColumn(table, "DurationMilliseconds");
            HttpStatusCode = AddIntegerColumn(table, "HttpStatusCode", true);
            Success = AddBooleanColumn(table, "Success");
            Error = AddMaxStringColumn(table, "Error", true);
            AddAuditableColumns(table);
            return this;
        }

        public OperationBuilder<AddColumnOperation> WebhookDeliveryAttemptId { get; set; }
        public OperationBuilder<AddColumnOperation> SiteId { get; set; }
        public OperationBuilder<AddColumnOperation> WebhookDeliveryId { get; set; }
        public OperationBuilder<AddColumnOperation> AttemptNumber { get; set; }
        public OperationBuilder<AddColumnOperation> StartedUtc { get; set; }
        public OperationBuilder<AddColumnOperation> CompletedUtc { get; set; }
        public OperationBuilder<AddColumnOperation> DurationMilliseconds { get; set; }
        public OperationBuilder<AddColumnOperation> HttpStatusCode { get; set; }
        public OperationBuilder<AddColumnOperation> Success { get; set; }
        public OperationBuilder<AddColumnOperation> Error { get; set; }
    }
}
