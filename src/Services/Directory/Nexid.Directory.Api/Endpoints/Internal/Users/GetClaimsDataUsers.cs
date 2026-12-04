using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Directory.Application.Features.Internal.Users;
using Nexid.Common.Hosting;

namespace Nexid.Directory.Api.Endpoints.Internal.Users;

/// <summary>GET <c>/internal/users/{id:guid}/claims-data</c>: Get claim source data of user.</summary>
public sealed class GetClaimsDataUsers : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal/users");
        group.MapGet("/{id:guid}/claims-data", (Guid id, Guid applicationId, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new GetClaimsDataQueryUsers(id, applicationId), ct).ToHttpResultAsync());
    }
}
