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

namespace Nexid.Tenant.Application.Features.Internal.DomainRoutes;

/// <summary>Handles <see cref="MatchQueryDomainRoutes"/> (GET <c>/internal/domain-routes/match</c>: The active domain route for an e-mail address (password, e-mail link and sign-up services enforce SSO-only domains).)</summary>
public sealed class MatchQueryHandlerDomainRoutes(ITenantContextTenancy tc, DomainRouteService routes) : IQueryHandlerCqrs<MatchQueryDomainRoutes, DomainRouteMatchContracts?>
{
    public async Task<DomainRouteMatchContracts?> HandleAsync(MatchQueryDomainRoutes query, CancellationToken ct)
    {
        if (!tc.Require().Limits.FederationConnectors) return null;
        var route = await routes.MatchAsync(query.Email, ct);
        return route is null ? null : new DomainRouteMatchContracts(route.Domain, route.StartPath, route.ProviderName, route.ForceSso);
    }
}
