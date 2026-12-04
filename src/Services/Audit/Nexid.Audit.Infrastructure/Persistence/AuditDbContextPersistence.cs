using Microsoft.EntityFrameworkCore;
using Nexid.Audit.Application.Abstractions;
using Nexid.Audit.Domain;
using Nexid.Auth.Persistence;
using Nexid.Common.Persistence.Providers;
using Nexid.Auth.Tenancy;

namespace Nexid.Audit.Infrastructure.Persistence;

public sealed class AuditDbContextPersistence(DbContextOptions<AuditDbContextPersistence> options, ITenantContextTenancy tenant) : ServiceDbContextPersistence(options, tenant), IAuditDbContextAbstractions
{
    public const string SchemaName = "audit";
    public override string Schema => SchemaName;

    public DbSet<AuditEvent> AuditEvents => Set<AuditEvent>();
    public DbSet<WebhookSubscription> WebhookSubscriptions => Set<WebhookSubscription>();
    public DbSet<WebhookDelivery> WebhookDeliveries => Set<WebhookDelivery>();

    protected override void ConfigureModel(ModelBuilder b)
    {
        b.Entity<AuditEvent>(e =>
        {
            // Append-only trigger (AuditSchemaHardening): EF Core must know it so SQL Server inserts avoid OUTPUT without INTO.
            e.ToTable("AuditEvents", t =>
            {
                if (Dialect.Provider == DatabaseProvider.SqlServer) t.HasTrigger(SqlServerDialectProviders.AppendOnlyTriggerName("AuditEvents"));
            });
            e.Property(x => x.Id).ValueGeneratedOnAdd();
            e.Property(x => x.EventType).HasMaxLength(128);
            e.Property(x => x.Service).HasMaxLength(64);
            e.Property(x => x.Hash).HasMaxLength(64);
            e.Property(x => x.PreviousHash).HasMaxLength(64);
            e.HasIndex(x => new { x.TenantId, x.Sequence }).IsUnique();
            e.HasIndex(x => x.SourceEventId).IsUnique();
            e.HasIndex(x => new { x.TenantId, x.EventType, x.Timestamp });
            e.HasIndex(x => new { x.TenantId, x.ActorId });
            e.HasIndex(x => new { x.TenantId, x.TargetId });
        });
        b.Entity<WebhookSubscription>(e =>
        {
            e.ToTable("WebhookSubscriptions");
            e.Property(x => x.Name).HasMaxLength(128);
            e.Property(x => x.Url).HasMaxLength(2048);
        });
        b.Entity<WebhookDelivery>(e =>
        {
            e.ToTable("WebhookDeliveries");
            e.HasOne(x => x.Subscription).WithMany().HasForeignKey(x => x.SubscriptionId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.AuditEvent).WithMany().HasForeignKey(x => x.AuditEventId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.Status, x.NextAttemptAt });
        });
    }
}
