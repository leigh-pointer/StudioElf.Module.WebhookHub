using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using Oqtane.Modules;
using Oqtane.Repository;
using Oqtane.Infrastructure;
using Oqtane.Repository.Databases.Interfaces;

namespace StudioElf.Module.WebhookHub.Repository
{
    public class WebhookHubContext : DBContextBase, ITransientService, IMultiDatabase
    {
        public virtual DbSet<Models.WebhookHub> WebhookHub { get; set; }

        public WebhookHubContext(IDBContextDependencies DBContextDependencies) : base(DBContextDependencies)
        {
            // ContextBase handles multi-tenant database connections
        }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<Models.WebhookHub>().ToTable(ActiveDatabase.RewriteName("StudioElfWebhookHub"));
        }
    }
}
