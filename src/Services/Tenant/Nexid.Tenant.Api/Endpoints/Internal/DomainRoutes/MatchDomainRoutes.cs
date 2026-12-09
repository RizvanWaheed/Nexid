using Nexid.Auth.Hosting;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;
using Nexid.Tenant.Application.Contracts;
using Nexid.Tenant.Application.Features.Internal.DomainRoutes;

namespace Nexid.Tenant.Api.Endpoints.Internal.DomainRoutes;

/// <summary>GET <c>/internal/domain-routes/match</c>: The active domain route for an e-mail address (password, e-mail link and sign-up services enforce SSO-only domains).</summary>
public sealed class MatchDomainRoutes : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal/domain-routes");
        group.MapGet("/match", (string? email, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new MatchQueryDomainRoutes(email), ct));
    }
}
