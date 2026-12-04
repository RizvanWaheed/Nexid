using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Directory.Application.Features.Internal.Users;
using Nexid.Common.Hosting;

namespace Nexid.Directory.Api.Endpoints.Internal.Users;

/// <summary>POST <c>/internal/users</c>: Create user.</summary>
public sealed class CreateUsers : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal/users");
        group.MapPost("/", (CreateUserRequestContracts request, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new CreateCommandUsers(request), ct));
    }
}
