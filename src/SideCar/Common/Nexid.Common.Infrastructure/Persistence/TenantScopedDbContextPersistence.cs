using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Nexid.Common.Persistence.Leases;
using Nexid.Common.Persistence.Providers;
using Nexid.Common.SharedKernel;
using Nexid.Common.Tenancy;

namespace Nexid.Common.Persistence;

/// <summary>
/// Common base of every service DbContext: own schema (PostgreSQL/SQL Server) or table prefix (Oracle/MySQL), tenant
/// query filters, the cross-tenant write guard and the lease table. Each platform derives its
/// <c>ServiceDbContextPersistence</c> from it and maps its shared tables in <see cref="ConfigureSharedTables"/> (the
/// identity platform: bus tables and Data Protection keys; the authorization platform: meta and revision tables).
/// Engine differences are handled by <see cref="ISqlDialectProviders"/> and <see cref="PortableModelPersistence"/>.
/// </summary>
public abstract class TenantScopedDbContextPersistence(DbContextOptions options, ITenantScopeTenancy tenantContext) : DbContext(options)
{
    public abstract string Schema { get; }

    /// <summary>Referenced by global query filters; parameterised per context instance.</summary>
    public Guid CurrentTenantId => tenantContext.TenantId ?? Guid.Empty;

    /// <summary>SQL dialect of the configured provider (available while the model is built).</summary>
    protected ISqlDialectProviders Dialect => DbContextDialectExtensionsPersistence.Dialect(this);

    /// <summary>Leases of the platform's lease table (mapped by <see cref="ConfigureSharedTables"/>).</summary>
    public DbSet<DistributedLease> Leases => Set<DistributedLease>();

    /// <summary>Maps the platform's shared tables, including the lease table; they are excluded from the service's migrations.</summary>
    protected abstract void ConfigureSharedTables(ModelBuilder builder);

    /// <summary>Maps the service's own entities.</summary>
    protected abstract void ConfigureModel(ModelBuilder builder);

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        PortableModelPersistence.ConfigureConventions(configurationBuilder, Dialect);

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var dialect = Dialect;
        if (dialect.SupportsSchemas) modelBuilder.HasDefaultSchema(Schema);
        ConfigureSharedTables(modelBuilder);

        ConfigureModel(modelBuilder);
        ApplyTenantFilters(modelBuilder);
        PortableModelPersistence.Apply(modelBuilder, dialect, Schema);
    }

    /// <summary>Physical, quoted table name of an entity for raw SQL (hardening DDL).</summary>
    public string QuotedTableOf<TEntity>() where TEntity : class
    {
        var entity = Model.FindEntityType(typeof(TEntity)) ?? throw new InvalidOperationException($"{typeof(TEntity).Name} is not mapped.");
        var schema = entity.GetSchema();
        var table = entity.GetTableName()!;
        return schema is null ? Dialect.Quote(table) : Dialect.Quote(schema) + "." + Dialect.Quote(table);
    }

    private void ApplyTenantFilters(ModelBuilder b)
    {
        var method = typeof(TenantScopedDbContextPersistence).GetMethod(nameof(ApplyTenantFilter), BindingFlags.NonPublic | BindingFlags.Instance)!;
        foreach (var type in b.Model.GetEntityTypes()
                     .Where(t => !t.IsOwned() && t.BaseType is null && typeof(ITenantOwnedDomain).IsAssignableFrom(t.ClrType))
                     .Select(t => t.ClrType)
                     .ToList())
        {
            method.MakeGenericMethod(type).Invoke(this, [b]);
        }
    }

    private void ApplyTenantFilter<T>(ModelBuilder b) where T : class, ITenantOwnedDomain =>
        b.Entity<T>().HasQueryFilter(e => e.TenantId == CurrentTenantId);

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        GuardTenantWrites();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        GuardTenantWrites();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void GuardTenantWrites()
    {
        foreach (var entry in ChangeTracker.Entries<ITenantOwnedDomain>())
        {
            if (entry.State is not (EntityState.Added or EntityState.Modified or EntityState.Deleted)) continue;
            if (entry.State == EntityState.Added && entry.Entity.TenantId == Guid.Empty)
            {
                entry.Entity.TenantId = tenantContext.TenantId
                    ?? throw new InvalidOperationException($"A tenant context is required to create {entry.Entity.GetType().Name}.");
                continue;
            }
            if (!tenantContext.IsSystem && tenantContext.TenantId is Guid current && entry.Entity.TenantId != current)
                throw new InvalidOperationException($"Cross-tenant write to {entry.Entity.GetType().Name} was blocked.");
        }
    }
}
