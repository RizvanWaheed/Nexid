using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Directory.Application.Features.Internal.Users;
using Nexid.Common.Hosting;

namespace Nexid.Directory.Api.Endpoints.Internal.Users;

/// <summary>GET <c>/internal/users/lookup</c>: Look up a user by name or e-mail.</summary>
public sealed class LookupUsers : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal/users");
        group.MapGet("/lookup", (string login, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new LookupQueryUsers(login), ct).ToHttpResultAsync());
    }
}
