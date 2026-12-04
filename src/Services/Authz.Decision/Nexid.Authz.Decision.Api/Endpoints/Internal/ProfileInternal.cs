using Nexid.Common.Cqrs;
using Nexid.Authz.Hosting;
using Nexid.Authz.Security;
using Nexid.Authz.Decision.Application.Contracts;
using Nexid.Authz.Decision.Application.Features.Entitlements;
using Nexid.Authz.Decision.Application.Features.Profile;
using Nexid.Common.Hosting;

namespace Nexid.Authz.Decision.Api.Endpoints.Internal;

/// <summary>GET <c>/internal/v1/profile</c>: Enabled models for the engines</summary>
public sealed class ProfileInternal : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Internal()
            .MapGet("/profile", (IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.QueryAsync(new GetProfileSummaryQueryProfile(), ct))
            .WithName("decision.internal.profile")
            .WithSummary("Enabled models for the engines");
}
