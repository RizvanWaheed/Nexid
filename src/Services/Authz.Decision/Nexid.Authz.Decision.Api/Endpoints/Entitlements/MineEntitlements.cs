using Nexid.Common.Cqrs;
using Nexid.Authz.Hosting;
using Nexid.Authz.Security;
using Nexid.Authz.Decision.Application.Contracts;
using Nexid.Authz.Decision.Application.Features.Entitlements;
using Nexid.Authz.Decision.Application.Features.Profile;
using Nexid.Common.Hosting;

namespace Nexid.Authz.Decision.Api.Endpoints.Entitlements;

/// <summary>GET <c>/v1/decision/entitlements/me</c>: The caller's entitlements</summary>
public sealed class MineEntitlements : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Self()
            .MapGet("/entitlements/me", (string? consistency, ICallerSecurity caller, IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.QueryAsync(new GetEntitlementsQueryEntitlements(caller.Id, consistency), ct))
            .WithName("decision.entitlements.me")
            .WithSummary("The caller's entitlements");
}
