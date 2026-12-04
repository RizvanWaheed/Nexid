using Nexid.Auth.Totp.Application.Contracts;
using Nexid.Auth.Totp.Application.Features.Public.TotpSignIn;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Totp.Api.Endpoints.Public.TotpSignIn;

/// <summary>POST <c>/api/auth/totp/verify</c>: Verify authenticator code.</summary>
public sealed class VerifyTotpSignIn : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapEdgeGroup("/api/auth/totp");
        group.MapPost("/verify", (VerifyCodeRequestContracts req, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new VerifyCommandTotpSignIn(req), ct).ToHttpResultAsync());
    }
}
