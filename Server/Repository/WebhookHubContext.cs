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
        private static readonly ValueConverter<DateTime, DateTime> _utcConverter = new(
            value => value,
            value => DateTime.SpecifyKind(value, DateTimeKind.Utc));

        private static readonly ValueConverter<DateTime?, DateTime?> _nullableUtcConverter = new(
            value => value,
            value => value.HasValue ? DateTime.SpecifyKind(value.Value, DateTimeKind.Utc) : value);

        public virtual DbSet<Models.WebhookHub> WebhookHub { get; set; }

        public virtual DbSet<Models.WebhookEvent> WebhookEvent { get; set; }

        public virtual DbSet<Models.WebhookEndpoint> WebhookEndpoint { get; set; }

        public virtual DbSet<Models.WebhookSubscription> WebhookSubscription { get; set; }

        public virtual DbSet<Models.WebhookDelivery> WebhookDelivery { get; set; }

        public virtual DbSet<Models.WebhookDeliveryAttempt> WebhookDeliveryAttempt { get; set; }

        public WebhookHubContext(IDBContextDependencies DBContextDependencies) : base(DBContextDependencies)
        {
            // ContextBase handles multi-tenant database connections
        }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<Models.WebhookHub>().ToTable(ActiveDatabase.RewriteName("StudioElfWebhookHub"));

            var webhookEvent = builder.Entity<Models.WebhookEvent>();
            webhookEvent.ToTable(ActiveDatabase.RewriteName("StudioElfWebhookHubEvent"));
            webhookEvent.Property(item => item.EventType).HasMaxLength(200);
            webhookEvent.Property(item => item.OccurredUtc).HasConversion(_utcConverter);
            webhookEvent.HasIndex(item => item.EventId)
                .IsUnique()
                .HasDatabaseName("IX_StudioElfWebhookHubEvent_EventId");
            webhookEvent.HasIndex(item => item.SiteId)
                .HasDatabaseName("IX_StudioElfWebhookHubEvent_SiteId");

            var endpoint = builder.Entity<Models.WebhookEndpoint>();
            endpoint.ToTable(ActiveDatabase.RewriteName("StudioElfWebhookHubEndpoint"));
            endpoint.Property(item => item.Name).HasMaxLength(200);
            endpoint.Property(item => item.Url).HasMaxLength(2000);
            endpoint.Property(item => item.ProtectedSecret).HasMaxLength(4000);
            endpoint.HasIndex(item => item.SiteId)
                .HasDatabaseName("IX_StudioElfWebhookHubEndpoint_SiteId");

            var subscription = builder.Entity<Models.WebhookSubscription>();
            subscription.ToTable(ActiveDatabase.RewriteName("StudioElfWebhookHubSubscription"));
            subscription.Property(item => item.EventType).HasMaxLength(200);
            subscription.HasOne<Models.WebhookEndpoint>()
                .WithMany()
                .HasForeignKey(item => item.WebhookEndpointId)
                .OnDelete(DeleteBehavior.Cascade);
            subscription.HasIndex(item => new { item.SiteId, item.WebhookEndpointId, item.EventType })
                .IsUnique()
                .HasDatabaseName("IX_StudioElfWebhookHubSubscription_SiteEndpointEventType");
            subscription.HasIndex(item => new { item.SiteId, item.EventType })
                .HasDatabaseName("IX_StudioElfWebhookHubSubscription_SiteEventType");

            var delivery = builder.Entity<Models.WebhookDelivery>();
            delivery.ToTable(ActiveDatabase.RewriteName("StudioElfWebhookHubDelivery"));
            delivery.Property(item => item.DestinationUrl).HasMaxLength(2000);
            delivery.Property(item => item.LastError).HasMaxLength(4000);
            delivery.Property(item => item.LastFailureCategory).HasMaxLength(50);
            delivery.Property(item => item.NextAttemptUtc).HasConversion(_utcConverter);
            delivery.Property(item => item.LastAttemptUtc).HasConversion(_nullableUtcConverter);
            delivery.Property(item => item.CompletedUtc).HasConversion(_nullableUtcConverter);
            delivery.Property(item => item.LeaseUntilUtc).HasConversion(_nullableUtcConverter);
            delivery.HasIndex(item => new { item.EventId, item.WebhookSubscriptionId })
                .IsUnique()
                .HasDatabaseName("IX_StudioElfWebhookHubDelivery_EventIdSubscriptionId");
            delivery.HasIndex(item => new { item.Status, item.NextAttemptUtc })
                .HasDatabaseName("IX_StudioElfWebhookHubDelivery_StatusNextAttemptUtc");
            delivery.HasIndex(item => item.SiteId)
                .HasDatabaseName("IX_StudioElfWebhookHubDelivery_SiteId");

            var attempt = builder.Entity<Models.WebhookDeliveryAttempt>();
            attempt.ToTable(ActiveDatabase.RewriteName("StudioElfWebhookHubDeliveryAttempt"));
            attempt.Property(item => item.Error).HasMaxLength(4000);
            attempt.Property(item => item.FailureCategory).HasMaxLength(50);
            attempt.Property(item => item.StartedUtc).HasConversion(_utcConverter);
            attempt.Property(item => item.CompletedUtc).HasConversion(_nullableUtcConverter);
            attempt.HasOne<Models.WebhookDelivery>()
                .WithMany()
                .HasForeignKey(item => item.WebhookDeliveryId)
                .OnDelete(DeleteBehavior.Cascade);
            attempt.HasIndex(item => item.WebhookDeliveryId)
                .HasDatabaseName("IX_StudioElfWebhookHubDeliveryAttempt_WebhookDeliveryId");
            attempt.HasIndex(item => new { item.SiteId, item.WebhookDeliveryId })
                .HasDatabaseName("IX_StudioElfWebhookHubDeliveryAttempt_SiteDelivery");
        }
    }
}
