using Nexid.Common.Cqrs;
using Nexid.Authz.Hosting;
using Nexid.Authz.Security;
using Nexid.Authz.Decision.Application.Contracts;
using Nexid.Authz.Decision.Application.Features.Entitlements;
using Nexid.Authz.Decision.Application.Features.Profile;
using Nexid.Common.Hosting;

namespace Nexid.Authz.Decision.Api.Endpoints.Internal;

/// <summary>POST <c>/internal/v1/token-entitlements</c>: Claims for a token Nexid is issuing</summary>
public sealed class TokenEntitlementsInternal : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Internal()
            .MapPost("/token-entitlements", (TokenEntitlementsRequestContracts request, IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.QueryAsync(new TokenEntitlementsQueryEntitlements(request), ct))
            .WithName("decision.internal.token_entitlements")
            .WithSummary("Claims for a token Nexid is issuing");
}
