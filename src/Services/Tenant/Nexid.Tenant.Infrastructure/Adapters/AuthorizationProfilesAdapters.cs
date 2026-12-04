using Nexid.Auth.Authorization;
using Nexid.Tenant.Application.Abstractions;
using Nexid.Tenant.Application.Contracts;

namespace Nexid.Tenant.Infrastructure.Adapters;

/// <summary><see cref="IAuthorizationProfilesAbstractions"/> over the decision service's internal profile API.</summary>
public sealed class AuthorizationProfilesAdapters(AuthorizationPlatformClientAuthorization client) : IAuthorizationProfilesAbstractions
{
    public Task<AuthorizationProfileViewContracts> GetAsync(Guid tenantId, CancellationToken ct) =>
        client.SendAsync<AuthorizationProfileViewContracts>(HttpMethod.Get, "internal/v1/profile/details", tenantId, null, ct);

    public Task<AuthorizationProfileViewContracts> PutAsync(Guid tenantId, AuthorizationProfileInputContracts input, CancellationToken ct) =>
        client.SendAsync<AuthorizationProfileViewContracts>(HttpMethod.Put, "internal/v1/profile", tenantId, input, ct);
}
