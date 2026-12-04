using System.Text.Json.Nodes;
using Nexid.Auth.Passkey.Infrastructure.Features.Account.Passkeys;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Passkey.Api.Endpoints.Account.Passkeys;

/// <summary>POST <c>/api/account/passkeys/options</c>: Get passkey registration options.</summary>
public sealed class CreateOptionsPasskeys : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapUserGroup("/api/account/passkeys");
        group.MapPost("/options", (IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new CreateOptionsCommandPasskeys(), ct));
    }
}
