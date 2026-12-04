using System.Text.Json.Nodes;
using Nexid.Auth.Passkey.Infrastructure.Contracts;
using Nexid.Auth.Passkey.Infrastructure.Features.Account.Passkeys;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Passkey.Api.Endpoints.Account.Passkeys;

/// <summary>POST <c>/api/account/passkeys</c>: Register a passkey.</summary>
public sealed class CreatePasskeys : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapUserGroup("/api/account/passkeys");
        group.MapPost("/", (RegisterPasskeyRequestContracts req, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new CreateCommandPasskeys(req), ct));
    }
}
