using Nexid.Common.Cqrs;
using Nexid.Authz.Hosting;
using Nexid.Authz.Decision.Application.Contracts;
using Nexid.Authz.Decision.Application.Features.Profile;
using Nexid.Common.Hosting;

namespace Nexid.Authz.Decision.Api.Endpoints.Internal;

/// <summary>GET <c>/internal/v1/profile/details</c>: The full access profile, for the Nexid console</summary>
public sealed class ProfileDetailsInternal : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Internal()
            .MapGet("/profile/details", (IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.QueryAsync(new GetAccessProfileQueryProfile(), ct))
            .WithName("decision.internal.profile.details")
            .WithSummary("The full access profile, for the Nexid console");
}
