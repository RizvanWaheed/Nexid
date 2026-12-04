using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Directory.Application.Features.Internal.Users;
using Nexid.Common.Hosting;

namespace Nexid.Directory.Api.Endpoints.Internal.Users;

/// <summary>POST <c>/internal/users/brief</c>: Get brief user records.</summary>
public sealed class QueryBriefUsers : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal/users");
        group.MapPost("/brief", (UserIdsRequestContracts request, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new QueryBriefQueryUsers(request), ct));
    }
}
