using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Messaging;
using Nexid.Auth.Tenancy;
using Nexid.Common.Persistence;

namespace Nexid.Auth.Persistence;

/// <summary>
/// Base DbContext of an identity service. The common base (<see cref="TenantScopedDbContextPersistence"/>) gives the own
/// schema or table prefix, tenant query filters, the cross-tenant write guard and leases; this adds the shared bus tables
/// (outbox, offsets, dead letters, leases) and a per-service Data Protection key ring.
/// </summary>
public abstract class ServiceDbContextPersistence(DbContextOptions options, ITenantContextTenancy tenantContext)
    : TenantScopedDbContextPersistence(options, tenantContext), IDataProtectionKeyContext
{
    public DbSet<EventEnvelopeMessaging> OutboxEvents => Set<EventEnvelopeMessaging>();
    public DbSet<ConsumerOffsetMessaging> ConsumerOffsets => Set<ConsumerOffsetMessaging>();
    public DbSet<DeadLetterMessaging> DeadLetters => Set<DeadLetterMessaging>();
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    protected override void ConfigureSharedTables(ModelBuilder builder)
    {
        BusModelMessaging.Configure(builder, owner: false);
        builder.Entity<DataProtectionKey>().ToTable("data_protection_keys");
    }
}
