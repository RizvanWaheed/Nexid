using Nexid.Common.Cqrs;
using Nexid.Authz.Hosting;
using Nexid.Authz.Security;
using Nexid.Authz.Decision.Application.Contracts;
using Nexid.Authz.Decision.Application.Features.Entitlements;
using Nexid.Authz.Decision.Application.Features.Profile;
using Nexid.Common.Hosting;

namespace Nexid.Authz.Decision.Api.Endpoints.Management.Profile;

/// <summary>GET <c>/v1/decision/profile</c>: The tenant's access-control profile</summary>
public sealed class GetProfile : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Management()
            .MapGet("/profile", (IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.QueryAsync(new GetAccessProfileQueryProfile(), ct))
            .WithName("decision.profile.get")
            .WithSummary("The tenant's access-control profile");
}
