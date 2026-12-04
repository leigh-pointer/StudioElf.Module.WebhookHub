using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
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

        public virtual DbSet<Models.WebhookEvent> WebhookEvent { get; set; }

        public WebhookHubContext(IDBContextDependencies DBContextDependencies) : base(DBContextDependencies)
        {
            // ContextBase handles multi-tenant database connections
        }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<Models.WebhookHub>().ToTable(ActiveDatabase.RewriteName("StudioElfWebhookHub"));

            builder.Entity<Models.WebhookEvent>().ToTable(ActiveDatabase.RewriteName("StudioElfWebhookHubEvent"));
            builder.Entity<Models.WebhookEvent>().Property(item => item.EventType).HasMaxLength(200);
            builder.Entity<Models.WebhookEvent>().Property(item => item.OccurredUtc)
                .HasConversion(new ValueConverter<DateTime, DateTime>(
                    value => value,
                    value => DateTime.SpecifyKind(value, DateTimeKind.Utc)));
            builder.Entity<Models.WebhookEvent>().HasIndex(item => item.EventId)
                .IsUnique()
                .HasDatabaseName("IX_StudioElfWebhookHubEvent_EventId");
            builder.Entity<Models.WebhookEvent>().HasIndex(item => item.SiteId)
                .HasDatabaseName("IX_StudioElfWebhookHubEvent_SiteId");
        }
    }
}
