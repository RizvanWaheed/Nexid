using Nexid.Common.Cqrs;
using Nexid.Authz.Hosting;
using Nexid.Authz.Security;
using Nexid.Authz.Decision.Application.Contracts;
using Nexid.Authz.Decision.Application.Features.Entitlements;
using Nexid.Authz.Decision.Application.Features.Profile;
using Nexid.Common.Hosting;

namespace Nexid.Authz.Decision.Api.Endpoints.Entitlements;

/// <summary>GET <c>/v1/decision/entitlements/{subject}</c>: A subject's roles, groups, permissions and attributes</summary>
public sealed class GetEntitlements : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Entitlements()
            .MapGet("/entitlements/{subject}", (string subject, string? consistency, IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.QueryAsync(new GetEntitlementsQueryEntitlements(subject, consistency), ct))
            .WithName("decision.entitlements.get")
            .WithSummary("A subject's roles, groups, permissions and attributes");
}
