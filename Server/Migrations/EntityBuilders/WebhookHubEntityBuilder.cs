using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Microsoft.EntityFrameworkCore.Migrations.Operations.Builders;
using Oqtane.Databases.Interfaces;
using Oqtane.Migrations;
using Oqtane.Migrations.EntityBuilders;

namespace StudioElf.Module.WebhookHub.Migrations.EntityBuilders
{
    public class WebhookHubEntityBuilder : AuditableBaseEntityBuilder<WebhookHubEntityBuilder>
    {
        private const string _entityTableName = "StudioElfWebhookHub";
        private readonly PrimaryKey<WebhookHubEntityBuilder> _primaryKey = new("PK_StudioElfWebhookHub", x => x.WebhookHubId);
        private readonly ForeignKey<WebhookHubEntityBuilder> _moduleForeignKey = new("FK_StudioElfWebhookHub_Module", x => x.ModuleId, "Module", "ModuleId", ReferentialAction.Cascade);

        public WebhookHubEntityBuilder(MigrationBuilder migrationBuilder, IDatabase database) : base(migrationBuilder, database)
        {
            EntityTableName = _entityTableName;
            PrimaryKey = _primaryKey;
            ForeignKeys.Add(_moduleForeignKey);
        }

        protected override WebhookHubEntityBuilder BuildTable(ColumnsBuilder table)
        {
            WebhookHubId = AddAutoIncrementColumn(table,"WebhookHubId");
            ModuleId = AddIntegerColumn(table,"ModuleId");
            Name = AddMaxStringColumn(table,"Name");
            AddAuditableColumns(table);
            return this;
        }

        public OperationBuilder<AddColumnOperation> WebhookHubId { get; set; }
        public OperationBuilder<AddColumnOperation> ModuleId { get; set; }
        public OperationBuilder<AddColumnOperation> Name { get; set; }
    }
}
