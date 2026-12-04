using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Federation.Application.Abstractions;
using Nexid.Auth.Federation.Domain;
using Nexid.Auth.Persistence;
using Nexid.Auth.Tenancy;

namespace Nexid.Auth.Federation.Infrastructure.Persistence;

public sealed class FederationDbContextPersistence(DbContextOptions<FederationDbContextPersistence> options, ITenantContextTenancy tenant) : ServiceDbContextPersistence(options, tenant), IFederationDbContextAbstractions
{
    public const string SchemaName = "federation";
    public override string Schema => SchemaName;

    public DbSet<ExternalIdentityProvider> Providers => Set<ExternalIdentityProvider>();
    public DbSet<ExternalLogin> Logins => Set<ExternalLogin>();

    protected override void ConfigureModel(ModelBuilder b)
    {
        b.Entity<ExternalIdentityProvider>(e =>
        {
            e.HasIndex(x => new { x.TenantId, x.Kind });
            e.Ignore(x => x.IsFederation);
        });
        b.Entity<ExternalLogin>(e =>
        {
            e.HasIndex(x => new { x.ProviderId, x.Subject }).IsUnique();
            e.HasIndex(x => x.UserId);
        });
    }
}
