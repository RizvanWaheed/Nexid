using Nexid.Common.Cqrs;
using Nexid.Tenant.Application.Contracts;

namespace Nexid.Tenant.Application.Features.Internal.DomainRoutes;

/// <summary>GET <c>/internal/domain-routes/match</c>: The active domain route for an e-mail address (password, e-mail link and sign-up services enforce SSO-only domains).</summary>
public sealed record MatchQueryDomainRoutes(string? Email) : IQueryCqrs<DomainRouteMatchContracts?>;
