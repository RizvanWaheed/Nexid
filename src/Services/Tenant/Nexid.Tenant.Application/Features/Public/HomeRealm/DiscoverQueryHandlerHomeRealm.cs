using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Nexid.Auth;
using Nexid.Auth.SharedKernel;
using Nexid.Auth.Tenancy;
using Nexid.Common.Cqrs;
using Nexid.Common.SharedKernel;
using Nexid.Tenant.Application.Contracts;
using Nexid.Tenant.Application.Features.Common;
using Nexid.Tenant.Application.Services;

namespace Nexid.Tenant.Application.Features.Public.HomeRealm;

/// <summary>Handles <see cref="DiscoverQueryHomeRealm"/> (POST <c>/api/auth/discover</c>: Home-realm discovery: where should this e-mail address sign in.)</summary>
public sealed class DiscoverQueryHandlerHomeRealm(ITenantContextTenancy tc, DomainRouteService routes) : IQueryHandlerCqrs<DiscoverQueryHomeRealm, DiscoverResponseContracts>
{
    public async Task<DiscoverResponseContracts> HandleAsync(DiscoverQueryHomeRealm query, CancellationToken ct)
    {
        var tenant = tc.Require();
        if (!tenant.Limits.FederationConnectors) return new DiscoverResponseContracts(null, null, false);
        var route = await routes.MatchAsync(query.Req.Email, ct);
        return route is null ? new DiscoverResponseContracts(null, null, false) : new DiscoverResponseContracts(route.StartPath, route.ProviderName, route.ForceSso);
    }
}
