using System.Text.Json.Nodes;
using Nexid.Auth.Passkey.Infrastructure.Features.Account.Passkeys;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Passkey.Api.Endpoints.Account.Passkeys;

/// <summary>DELETE <c>/api/account/passkeys/{id:guid}</c>: Delete passkey.</summary>
public sealed class DeletePasskeys : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapUserGroup("/api/account/passkeys");
        group.MapDelete("/{id:guid}", (Guid id, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new DeleteCommandPasskeys(id), ct).ToHttpResultAsync());
    }
}
