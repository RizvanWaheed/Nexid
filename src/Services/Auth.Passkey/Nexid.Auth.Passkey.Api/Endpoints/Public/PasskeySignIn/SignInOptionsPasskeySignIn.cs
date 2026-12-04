using System.Text.Json.Nodes;
using Fido2NetLib;
using Nexid.Auth.Passkey.Application.Contracts;
using Nexid.Auth.Passkey.Infrastructure.Features.Public.PasskeySignIn;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Passkey.Api.Endpoints.Public.PasskeySignIn;

/// <summary>POST <c>/api/auth/passkey/options</c>: Get passkey sign-in options.</summary>
public sealed class SignInOptionsPasskeySignIn : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapEdgeGroup("/api/auth/passkey");
        group.MapPost("/options", (PasskeyOptionsRequestContracts req, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new SignInOptionsCommandPasskeySignIn(req), ct));
    }
}
