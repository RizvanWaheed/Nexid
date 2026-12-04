using Microsoft.EntityFrameworkCore;
using Nexid.Authz.Persistence;
using Nexid.Authz.Tenancy;
using Nexid.Authz.Decision.Application.Abstractions;
using Nexid.Authz.Decision.Domain;
using Nexid.Common.Persistence;

namespace Nexid.Authz.Decision.Infrastructure.Persistence;

/// <summary>Schema <c>authz_decision</c> (PostgreSQL, SQL Server) or table prefix <c>authz_decision_</c> (Oracle, MySQL).</summary>
public sealed class DecisionDbContextPersistence(DbContextOptions<DecisionDbContextPersistence> options, ITenantContextTenancy tenant) : ServiceDbContextPersistence(options, tenant), IDecisionDbContextAbstractions
{
    public const string SchemaName = "authz_decision";
    public override string Schema => SchemaName;

    public DbSet<EngineBinding> Bindings => Set<EngineBinding>();
    public DbSet<DecisionSettings> Settings => Set<DecisionSettings>();
    public DbSet<DecisionRecord> Records => Set<DecisionRecord>();
    public DbSet<AccessProfile> Profiles => Set<AccessProfile>();

    protected override void ConfigureModel(ModelBuilder b)
    {
        b.Entity<EngineBinding>(e =>
        {
            e.ToTable("bindings");
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).HasMaxLength(64);
            e.Property(x => x.ResourceType).HasMaxLength(64);
            e.Property(x => x.Action).HasMaxLength(128);
            e.Property(x => x.Engines).HasConversion(new JsonValueConverterPersistence<List<string>>(), new JsonValueComparerPersistence<List<string>>()).HasMaxLength(256);
            e.Property(x => x.Algorithm).HasConversion<string>().HasMaxLength(32);
            e.Property(x => x.Description).HasMaxLength(2000);
            e.Property(x => x.Version).IsConcurrencyToken();
            e.HasIndex(x => new { x.TenantId, x.Name }).IsUnique();
            e.HasIndex(x => new { x.TenantId, x.ResourceType, x.Action }).IsUnique();
        });
        b.Entity<DecisionSettings>(e =>
        {
            e.ToTable("settings");
            e.HasKey(x => x.TenantId);
            e.Property(x => x.DefaultEngines).HasConversion(new JsonValueConverterPersistence<List<string>>(), new JsonValueComparerPersistence<List<string>>()).HasMaxLength(256);
            e.Property(x => x.DefaultAlgorithm).HasConversion<string>().HasMaxLength(32);
            e.Property(x => x.Logging).HasConversion<string>().HasMaxLength(16);
        });
        b.Entity<AccessProfile>(e =>
        {
            e.ToTable("profiles");
            e.HasKey(x => x.TenantId);
            e.Property(x => x.EnabledModels).HasConversion(new JsonValueConverterPersistence<List<string>>(), new JsonValueComparerPersistence<List<string>>()).HasMaxLength(128);
            e.Property(x => x.Delivery).HasConversion<string>().HasMaxLength(16);
            e.Property(x => x.Content).HasConversion(new JsonValueConverterPersistence<List<string>>(), new JsonValueComparerPersistence<List<string>>()).HasMaxLength(128);
            e.Property(x => x.Attributes).HasConversion(new JsonValueConverterPersistence<List<string>>(), new JsonValueComparerPersistence<List<string>>()).HasMaxLength(4000);
            e.Property(x => x.UpdatedBy).HasMaxLength(300);
            e.Property(x => x.Version).IsConcurrencyToken();
        });
        b.Entity<DecisionRecord>(e =>
        {
            e.ToTable("decisions");
            e.HasKey(x => x.Id);
            e.Property(x => x.Subject).HasMaxLength(330);
            e.Property(x => x.Action).HasMaxLength(128);
            e.Property(x => x.Resource).HasMaxLength(330);
            e.Property(x => x.Effect).HasConversion<string>().HasMaxLength(16);
            e.Property(x => x.Binding).HasMaxLength(64);
            e.Property(x => x.Engines).HasMaxLength(2000);
            e.Property(x => x.Caller).HasMaxLength(300);
            e.Property(x => x.TraceId).HasMaxLength(32);
            e.HasIndex(x => new { x.TenantId, x.At });
            e.HasIndex(x => new { x.TenantId, x.Subject, x.At });
            e.HasIndex(x => new { x.TenantId, x.Resource, x.At });
        });
    }
}
