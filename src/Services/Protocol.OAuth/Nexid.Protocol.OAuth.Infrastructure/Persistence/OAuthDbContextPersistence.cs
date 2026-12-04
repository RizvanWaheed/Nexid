using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Persistence;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.OAuth.Application.Abstractions;
using Nexid.Protocol.OAuth.Domain;
using Nexid.Protocols.OpenIddict;

namespace Nexid.Protocol.OAuth.Infrastructure.Persistence;

/// <summary>Owner of the "oauth" schema: OpenIddict stores + client links. The OIDC service maps the OpenIddict tables only.</summary>
public sealed class OAuthDbContextPersistence(DbContextOptions<OAuthDbContextPersistence> options, ITenantContextTenancy tenant) : ServiceDbContextPersistence(options, tenant), IOAuthDbContextAbstractions
{
    public override string Schema => NexidScopes.StoreSchema;

    public DbSet<OAuthClient> Clients => Set<OAuthClient>();

    protected override void ConfigureModel(ModelBuilder b)
    {
        b.UseOpenIddict<Guid>();
        b.Entity<OAuthClient>(e =>
        {
            e.ToTable("Clients");
            e.Property(x => x.ClientId).HasMaxLength(128);
            e.HasIndex(x => x.ClientId).IsUnique();
            e.HasIndex(x => x.ApplicationId).IsUnique();
            e.Ignore(x => x.IsConfidential);
            e.Ignore(x => x.Protocol);
        });
    }
}
