using Nexid.Common.Cqrs;
using Nexid.Auth.Tenancy;
using Nexid.Tenant.Application.Abstractions;
using Nexid.Tenant.Application.Contracts;

namespace Nexid.Tenant.Application.Features.Admin.TenantSettings;

/// <summary>Handles <see cref="GetAuthorizationProfileQueryTenantSettings"/>.</summary>
public sealed class GetAuthorizationProfileQueryHandlerTenantSettings(ITenantContextTenancy tc, IAuthorizationProfilesAbstractions profiles)
    : IQueryHandlerCqrs<GetAuthorizationProfileQueryTenantSettings, AuthorizationProfileViewContracts>
{
    public Task<AuthorizationProfileViewContracts> HandleAsync(GetAuthorizationProfileQueryTenantSettings query, CancellationToken ct) =>
        profiles.GetAsync(tc.Require().Id, ct);
}
