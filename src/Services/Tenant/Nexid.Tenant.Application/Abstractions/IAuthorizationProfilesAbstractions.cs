using Nexid.Tenant.Application.Contracts;

namespace Nexid.Tenant.Application.Abstractions;

/// <summary>The access-control profile of a tenant, kept by the authorization services.</summary>
public interface IAuthorizationProfilesAbstractions
{
    Task<AuthorizationProfileViewContracts> GetAsync(Guid tenantId, CancellationToken ct);
    Task<AuthorizationProfileViewContracts> PutAsync(Guid tenantId, AuthorizationProfileInputContracts input, CancellationToken ct);
}
