using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Persistence;
using Nexid.Auth.Tenancy;
using Nexid.Protocols.OpenIddict;

namespace Nexid.Protocol.Oidc.Infrastructure.Persistence;

/// <summary>Maps only the OpenIddict tables of the "oauth" schema, which the OAuth 2.0 service owns and creates.</summary>
public sealed class OidcStoreDbContextPersistence(DbContextOptions<OidcStoreDbContextPersistence> options, ITenantContextTenancy tenant) : ServiceDbContextPersistence(options, tenant)
{
    public override string Schema => NexidScopes.StoreSchema;

    protected override void ConfigureModel(ModelBuilder b) => b.UseOpenIddict<Guid>();
}
