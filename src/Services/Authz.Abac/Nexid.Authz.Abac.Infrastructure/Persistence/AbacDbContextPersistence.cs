using Microsoft.EntityFrameworkCore;
using Nexid.Authz.Abac.Application.Abstractions;
using Nexid.Authz.Abac.Domain;
using Nexid.Authz.Persistence;
using Nexid.Authz.Tenancy;
using Nexid.Common.Persistence;

namespace Nexid.Authz.Abac.Infrastructure.Persistence;

/// <summary>Schema <c>authz_abac</c> (PostgreSQL, SQL Server) or table prefix <c>authz_abac_</c> (Oracle, MySQL).</summary>
public sealed class AbacDbContextPersistence(DbContextOptions<AbacDbContextPersistence> options, ITenantContextTenancy tenant) : ServiceDbContextPersistence(options, tenant), IAbacDbContextAbstractions
{
    public const string SchemaName = "authz_abac";
    public override string Schema => SchemaName;

    public DbSet<Policy> Policies => Set<Policy>();
    public DbSet<AbacSettings> Settings => Set<AbacSettings>();
    public DbSet<AttributeDefinition> AttributeDefinitions => Set<AttributeDefinition>();
    public DbSet<AttributeRecord> AttributeRecords => Set<AttributeRecord>();

    protected override void ConfigureModel(ModelBuilder b)
    {
        b.Entity<Policy>(e =>
        {
            e.ToTable("policies");
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).HasMaxLength(128);
            e.Property(x => x.Description).HasMaxLength(2000);
            e.Property(x => x.Condition).HasMaxLength(8192);
            e.Property(x => x.Algorithm).HasConversion<string>().HasMaxLength(32);
            // Rules (with their obligations) are one JSON document on every engine.
            e.Property(x => x.Rules).HasConversion(new JsonValueConverterPersistence<List<PolicyRule>>(), new JsonValueComparerPersistence<List<PolicyRule>>());
            e.Property(x => x.Version).IsConcurrencyToken();
            e.HasIndex(x => new { x.TenantId, x.Name }).IsUnique();
        });
        b.Entity<AbacSettings>(e =>
        {
            e.ToTable("settings");
            e.HasKey(x => x.TenantId);
            e.Property(x => x.PolicyAlgorithm).HasConversion<string>().HasMaxLength(32);
        });
        b.Entity<AttributeDefinition>(e =>
        {
            e.ToTable("attribute_definitions");
            e.HasKey(x => x.Id);
            e.Ignore(x => x.Path);
            e.Property(x => x.Name).HasMaxLength(200);
            e.Property(x => x.Category).HasConversion<string>().HasMaxLength(16);
            e.Property(x => x.Type).HasConversion<string>().HasMaxLength(16);
            e.Property(x => x.Description).HasMaxLength(2000);
            e.Property(x => x.Source).HasMaxLength(200);
            e.HasIndex(x => new { x.TenantId, x.Category, x.Name }).IsUnique();
        });
        b.Entity<AttributeRecord>(e =>
        {
            e.ToTable("attribute_records");
            e.HasKey(x => x.Id);
            e.Property(x => x.Key).HasMaxLength(330);
            e.Property(x => x.UpdatedBy).HasMaxLength(300);
            e.HasIndex(x => new { x.TenantId, x.Key }).IsUnique();
        });
    }
}
