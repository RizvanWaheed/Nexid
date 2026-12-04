using System.Text.Json.Nodes;
using Nexid.Auth.Passkey.Application.Contracts;
using Nexid.Auth.Passkey.Application.Features.Account.Passkeys;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Passkey.Api.Endpoints.Account.Passkeys;

/// <summary>PATCH <c>/api/account/passkeys/{id:guid}</c>: Rename a passkey.</summary>
public sealed class RenamePasskeys : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapUserGroup("/api/account/passkeys");
        group.MapPatch("/{id:guid}", (Guid id, RenamePasskeyRequestContracts req, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new RenameCommandPasskeys(id, req), ct).ToHttpResultAsync());
    }
}
