using System.Text.Json.Nodes;
using Fido2NetLib;
using Nexid.Auth.Passkey.Infrastructure.Contracts;
using Nexid.Auth.Passkey.Infrastructure.Features.Public.PasskeySignIn;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Passkey.Api.Endpoints.Public.PasskeySignIn;

/// <summary>POST <c>/api/auth/passkey/mfa/verify</c>: Verify passkey as second factor.</summary>
public sealed class MfaVerifyPasskeySignIn : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapEdgeGroup("/api/auth/passkey");
        group.MapPost("/mfa/verify", (PasskeyVerifyRequestContracts req, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new MfaVerifyCommandPasskeySignIn(req), ct).ToHttpResultAsync());
    }
}
