using Nexid.Auth.Hosting;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;
using Nexid.Tenant.Application.Contracts;
using Nexid.Tenant.Application.Features.Public.HomeRealm;

namespace Nexid.Tenant.Api.Endpoints.Public.HomeRealm;

/// <summary>POST <c>/api/auth/discover</c>: Home-realm discovery: where should this e-mail address sign in.</summary>
public sealed class DiscoverHomeRealm : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapEdgeGroup("/api/auth");
        group.MapPost("/discover", (DiscoverRequestContracts req, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new DiscoverQueryHomeRealm(req), ct));
    }
}
