using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Microsoft.EntityFrameworkCore.Migrations.Operations.Builders;
using Oqtane.Databases.Interfaces;
using Oqtane.Migrations;
using Oqtane.Migrations.EntityBuilders;

namespace StudioElf.Module.WebhookHub.Migrations.EntityBuilders
{
    public class WebhookSubscriptionEntityBuilder : AuditableBaseEntityBuilder<WebhookSubscriptionEntityBuilder>
    {
        private const string _entityTableName = "StudioElfWebhookHubSubscription";
        private readonly PrimaryKey<WebhookSubscriptionEntityBuilder> _primaryKey = new("PK_StudioElfWebhookHubSubscription", x => x.WebhookSubscriptionId);
        private readonly ForeignKey<WebhookSubscriptionEntityBuilder> _endpointForeignKey = new("FK_StudioElfWebhookHubSubscription_Endpoint", x => x.WebhookEndpointId, "StudioElfWebhookHubEndpoint", "WebhookEndpointId", ReferentialAction.Cascade);

        public WebhookSubscriptionEntityBuilder(MigrationBuilder migrationBuilder, IDatabase database) : base(migrationBuilder, database)
        {
            EntityTableName = _entityTableName;
            PrimaryKey = _primaryKey;
            ForeignKeys.Add(_endpointForeignKey);
        }

        protected override WebhookSubscriptionEntityBuilder BuildTable(ColumnsBuilder table)
        {
            WebhookSubscriptionId = AddAutoIncrementColumn(table, "WebhookSubscriptionId");
            SiteId = AddIntegerColumn(table, "SiteId");
            WebhookEndpointId = AddIntegerColumn(table, "WebhookEndpointId");
            EventType = AddStringColumn(table, "EventType", 200);
            IsEnabled = AddBooleanColumn(table, "IsEnabled");
            AddAuditableColumns(table);
            return this;
        }

        public OperationBuilder<AddColumnOperation> WebhookSubscriptionId { get; set; }
        public OperationBuilder<AddColumnOperation> SiteId { get; set; }
        public OperationBuilder<AddColumnOperation> WebhookEndpointId { get; set; }
        public OperationBuilder<AddColumnOperation> EventType { get; set; }
        public OperationBuilder<AddColumnOperation> IsEnabled { get; set; }
    }
}
