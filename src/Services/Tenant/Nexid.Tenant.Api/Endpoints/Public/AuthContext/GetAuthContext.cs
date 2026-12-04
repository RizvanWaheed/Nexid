using System.Text.Json;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Tenant.Application.Features.Public.AuthContext;
using Nexid.Common.Hosting;

namespace Nexid.Tenant.Api.Endpoints.Public.AuthContext;

/// <summary>GET <c>/api/auth/context</c>: Get context.</summary>
public sealed class GetAuthContext : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapEdgeGroup("/api/auth");
        group.MapGet("/context", (string? returnUrl, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new GetQueryAuthContext(returnUrl), ct));
    }
}
