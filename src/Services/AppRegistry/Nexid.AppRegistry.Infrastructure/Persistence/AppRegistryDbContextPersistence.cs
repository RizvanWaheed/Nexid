using Microsoft.EntityFrameworkCore;
using Nexid.AppRegistry.Application.Abstractions;
using Nexid.AppRegistry.Domain;
using Nexid.Auth.Persistence;
using Nexid.Common.Persistence.Providers;
using Nexid.Auth.Tenancy;
using Nexid.Common.Persistence;

namespace Nexid.AppRegistry.Infrastructure.Persistence;

public sealed class AppRegistryDbContextPersistence(DbContextOptions<AppRegistryDbContextPersistence> options, ITenantContextTenancy tenant) : ServiceDbContextPersistence(options, tenant), IAppRegistryDbContextAbstractions
{
    public const string SchemaName = "appregistry";
    public override string Schema => SchemaName;

    public DbSet<RegisteredApp> Apps => Set<RegisteredApp>();

    protected override void ConfigureModel(ModelBuilder b)
    {
        b.Entity<RegisteredApp>(e =>
        {
            e.ToTable("Applications");
            e.Property(x => x.DisplayName).HasMaxLength(256);
            e.Property(x => x.Source).HasMaxLength(16);
            e.Property(x => x.ProtocolKey).HasMaxLength(512);
            e.Property(x => x.PrivacyPolicyUrl).HasMaxLength(2048);
            e.Property(x => x.TermsUrl).HasMaxLength(2048);
            e.HasUniqueIndexWhere(Dialect, IndexConditionProviders.NotNull(nameof(RegisteredApp.ProtocolKey)),
                nameof(RegisteredApp.TenantId), nameof(RegisteredApp.Protocol), nameof(RegisteredApp.ProtocolKey));
            e.HasIndex(x => new { x.TenantId, x.IsReferenceApp });
            e.OwnsManyJson(x => x.ClaimMappings, Dialect);
        });
    }
}
