using Microsoft.EntityFrameworkCore;
using Nexid.Protocol.Saml.Domain;

namespace Nexid.Protocol.Saml.Application.Abstractions;

public interface ISamlDbContextAbstractions
{
    DbSet<SamlServiceProvider> ServiceProviders { get; }
    DbSet<SamlIdentityProvider> IdentityProviders { get; }
    DbSet<SamlExternalLink> Links { get; }
    DbSet<SamlParticipation> Participations { get; }
    DbSet<SamlLogoutChain> LogoutChains { get; }
    DbSet<TenantSigningKey> SigningKeys { get; }
    DbSet<ConsumedAssertion> ConsumedAssertions { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
