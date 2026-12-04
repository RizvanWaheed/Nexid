using System.Text.Json.Nodes;
using Nexid.Auth.Passkey.Application.Features.Account.Passkeys;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Passkey.Api.Endpoints.Account.Passkeys;

/// <summary>GET <c>/api/account/passkeys</c>: List my passkeys.</summary>
public sealed class QueryPasskeys : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapUserGroup("/api/account/passkeys");
        group.MapGet("/", (IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new ListQueryPasskeys(), ct));
    }
}
