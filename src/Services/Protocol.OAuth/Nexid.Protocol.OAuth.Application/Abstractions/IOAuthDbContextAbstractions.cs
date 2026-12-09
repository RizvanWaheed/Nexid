using Microsoft.EntityFrameworkCore;
using Nexid.Protocol.OAuth.Domain;

namespace Nexid.Protocol.OAuth.Application.Abstractions;

public interface IOAuthDbContextAbstractions
{
    DbSet<OAuthClient> Clients { get; }
    DbSet<ApiResource> ApiResources { get; }
    DbSet<RegistrationPolicy> RegistrationPolicies { get; }
    DbSet<InitialAccessToken> InitialAccessTokens { get; }
    DbSet<CibaRequest> CibaRequests { get; }
    DbSet<CibaPolicy> CibaPolicies { get; }
    DbSet<CibaUserCode> CibaUserCodes { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
