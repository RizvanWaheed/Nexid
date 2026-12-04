using Microsoft.EntityFrameworkCore;
using Nexid.Authz.Persistence;
using Nexid.Common.Persistence.Providers;
using Nexid.Authz.Tenancy;
using Nexid.Authz.Rebac.Application.Abstractions;
using Nexid.Authz.Rebac.Domain;
using Nexid.Common.Persistence;

namespace Nexid.Authz.Rebac.Infrastructure.Persistence;

/// <summary>Schema <c>authz_rebac</c> (PostgreSQL, SQL Server) or table prefix <c>authz_rebac_</c> (Oracle, MySQL).</summary>
public sealed class RebacDbContextPersistence(DbContextOptions<RebacDbContextPersistence> options, ITenantContextTenancy tenant) : ServiceDbContextPersistence(options, tenant), IRebacDbContextAbstractions
{
    public const string SchemaName = "authz_rebac";
    public override string Schema => SchemaName;

    public DbSet<RelationTuple> Tuples => Set<RelationTuple>();
    public DbSet<SchemaVersion> Schemas => Set<SchemaVersion>();

    protected override void ConfigureModel(ModelBuilder b)
    {
        b.Entity<RelationTuple>(e =>
        {
            e.ToTable("tuples");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedOnAdd();
            e.Ignore(x => x.Key);
            e.Property(x => x.ObjectType).HasMaxLength(64);
            e.Property(x => x.ObjectId).HasMaxLength(TupleKey.MaxIdLength);
            e.Property(x => x.Relation).HasMaxLength(64);
            e.Property(x => x.SubjectType).HasMaxLength(64);
            e.Property(x => x.SubjectId).HasMaxLength(TupleKey.MaxIdLength);
            e.Property(x => x.SubjectRelation).HasMaxLength(64);
            e.Property(x => x.CreatedBy).HasMaxLength(300);
            // Forward lookups (check): object#relation at a revision.
            e.HasIndex(x => new { x.TenantId, x.ObjectType, x.ObjectId, x.Relation, x.CreatedRevision });
            // Reverse lookups (lookup-subjects, deletes by subject).
            e.HasIndex(x => new { x.TenantId, x.SubjectType, x.SubjectId, x.SubjectRelation });
            // Watch.
            e.HasIndex(x => new { x.TenantId, x.CreatedRevision });
            e.HasIndex(x => new { x.TenantId, x.DeletedRevision });
            // At most one live row per relationship.
            e.HasUniqueIndexWhere(Dialect, IndexConditionProviders.IsTrue(nameof(RelationTuple.Live)),
                nameof(RelationTuple.TenantId), nameof(RelationTuple.ObjectType), nameof(RelationTuple.ObjectId), nameof(RelationTuple.Relation),
                nameof(RelationTuple.SubjectType), nameof(RelationTuple.SubjectId), nameof(RelationTuple.SubjectRelation));
        });
        b.Entity<SchemaVersion>(e =>
        {
            e.ToTable("schemas");
            e.HasKey(x => new { x.TenantId, x.Version });
            e.Property(x => x.CreatedBy).HasMaxLength(300);
        });
    }
}
