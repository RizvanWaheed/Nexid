using Microsoft.EntityFrameworkCore;
using Nexid.Authz.Tenancy;
using Nexid.Common.Persistence;

namespace Nexid.Authz.Persistence;

/// <summary>
/// Base DbContext of an authorization service. The common base (<see cref="TenantScopedDbContextPersistence"/>) gives the
/// own schema or table prefix, tenant query filters, the cross-tenant write guard and leases; this adds the shared
/// <c>authz_meta</c> lease table and the tenant revision and change tables.
/// </summary>
public abstract class ServiceDbContextPersistence(DbContextOptions options, ITenantContextTenancy tenantContext)
    : TenantScopedDbContextPersistence(options, tenantContext)
{
    public DbSet<TenantRevisionPersistence> Revisions => Set<TenantRevisionPersistence>();
    public DbSet<ChangeRecordPersistence> Changes => Set<ChangeRecordPersistence>();

    protected override void ConfigureSharedTables(ModelBuilder builder)
    {
        MetaModelPersistence.Configure(builder, owner: false);
        RevisionModelPersistence.Configure(builder);
    }
}
