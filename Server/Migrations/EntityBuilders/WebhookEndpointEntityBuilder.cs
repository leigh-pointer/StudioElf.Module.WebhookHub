using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Microsoft.EntityFrameworkCore.Migrations.Operations.Builders;
using Oqtane.Databases.Interfaces;
using Oqtane.Migrations;
using Oqtane.Migrations.EntityBuilders;

namespace StudioElf.Module.WebhookHub.Migrations.EntityBuilders
{
    public class WebhookEndpointEntityBuilder : AuditableBaseEntityBuilder<WebhookEndpointEntityBuilder>
    {
        private const string _entityTableName = "StudioElfWebhookHubEndpoint";
        private readonly PrimaryKey<WebhookEndpointEntityBuilder> _primaryKey = new("PK_StudioElfWebhookHubEndpoint", x => x.WebhookEndpointId);

        public WebhookEndpointEntityBuilder(MigrationBuilder migrationBuilder, IDatabase database) : base(migrationBuilder, database)
        {
            EntityTableName = _entityTableName;
            PrimaryKey = _primaryKey;
        }

        protected override WebhookEndpointEntityBuilder BuildTable(ColumnsBuilder table)
        {
            WebhookEndpointId = AddAutoIncrementColumn(table, "WebhookEndpointId");
            SiteId = AddIntegerColumn(table, "SiteId");
            Name = AddStringColumn(table, "Name", 200);
            Url = AddStringColumn(table, "Url", 2000);
            IsEnabled = AddBooleanColumn(table, "IsEnabled");
            TimeoutSeconds = AddIntegerColumn(table, "TimeoutSeconds");
            AddAuditableColumns(table);
            return this;
        }

        public OperationBuilder<AddColumnOperation> WebhookEndpointId { get; set; }
        public OperationBuilder<AddColumnOperation> SiteId { get; set; }
        public OperationBuilder<AddColumnOperation> Name { get; set; }
        public OperationBuilder<AddColumnOperation> Url { get; set; }
        public OperationBuilder<AddColumnOperation> IsEnabled { get; set; }
        public OperationBuilder<AddColumnOperation> TimeoutSeconds { get; set; }
    }
}
