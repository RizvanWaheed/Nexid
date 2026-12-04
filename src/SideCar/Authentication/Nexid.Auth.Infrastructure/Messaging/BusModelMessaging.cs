using Microsoft.EntityFrameworkCore;
using Nexid.Common.Persistence.Leases;

namespace Nexid.Auth.Messaging;

/// <summary>
/// Mapping of the shared "bus" tables. Every service maps them (excluded from its own migrations) to publish and consume
/// in its own transactions; <see cref="BusDbContextMessaging"/> owns them and creates them on first start.
/// </summary>
public static class BusModelMessaging
{
    public const string Schema = "bus";

    public static void Configure(ModelBuilder b, bool owner)
    {
        b.Entity<EventEnvelopeMessaging>(e =>
        {
            e.ToTable("events", Schema, t => { if (!owner) t.ExcludeFromMigrations(); });
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
            e.Property(x => x.Sequence).HasColumnName("seq");
            e.Property(x => x.Type).HasColumnName("type").HasMaxLength(200);
            e.Property(x => x.TenantId).HasColumnName("tenant_id");
            e.Property(x => x.Payload).HasColumnName("payload");
            e.Property(x => x.Producer).HasColumnName("producer").HasMaxLength(64);
            e.Property(x => x.OccurredAt).HasColumnName("occurred_at");
            // Unique: two sequencers racing after a lease expiry cannot both commit the same number.
            e.HasIndex(x => x.Sequence).IsUnique().HasDatabaseName("ux_events_seq");
            e.HasIndex(x => new { x.Type, x.Sequence }).HasDatabaseName("ix_events_type_seq");
            e.HasIndex(x => x.OccurredAt).HasDatabaseName("ix_events_occurred_at");
        });
        b.Entity<ConsumerOffsetMessaging>(e =>
        {
            e.ToTable("consumer_offsets", Schema, t => { if (!owner) t.ExcludeFromMigrations(); });
            e.HasKey(x => x.Consumer);
            e.Property(x => x.Consumer).HasColumnName("consumer").HasMaxLength(100);
            e.Property(x => x.LastSequence).HasColumnName("last_seq");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
        });
        b.Entity<DeadLetterMessaging>(e =>
        {
            e.ToTable("dead_letters", Schema, t => { if (!owner) t.ExcludeFromMigrations(); });
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
            e.Property(x => x.Consumer).HasColumnName("consumer").HasMaxLength(100);
            e.Property(x => x.EventId).HasColumnName("event_id");
            e.Property(x => x.Type).HasColumnName("type").HasMaxLength(200);
            e.Property(x => x.Error).HasColumnName("error");
            e.Property(x => x.FailedAt).HasColumnName("failed_at");
            e.HasIndex(x => x.FailedAt).HasDatabaseName("ix_dead_letters_failed_at");
        });
        b.Entity<DistributedLease>(e =>
        {
            e.ToTable("leases", Schema, t => { if (!owner) t.ExcludeFromMigrations(); });
            e.HasKey(x => x.Name);
            e.Property(x => x.Name).HasColumnName("name").HasMaxLength(200);
            e.Property(x => x.Owner).HasColumnName("owner").HasMaxLength(200);
            e.Property(x => x.ExpiresAt).HasColumnName("expires_at");
        });
    }
}
