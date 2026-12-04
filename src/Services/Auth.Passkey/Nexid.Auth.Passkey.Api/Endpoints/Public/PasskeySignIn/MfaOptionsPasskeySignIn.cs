using System.Text.Json.Nodes;
using Fido2NetLib;
using Nexid.Auth.Passkey.Application.Contracts;
using Nexid.Auth.Passkey.Infrastructure.Features.Public.PasskeySignIn;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Passkey.Api.Endpoints.Public.PasskeySignIn;

/// <summary>POST <c>/api/auth/passkey/mfa/options</c>: Get passkey options for step-up.</summary>
public sealed class MfaOptionsPasskeySignIn : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapEdgeGroup("/api/auth/passkey");
        group.MapPost("/mfa/options", (PendingOptionsRequestContracts req, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new MfaOptionsCommandPasskeySignIn(req), ct));
    }
}
