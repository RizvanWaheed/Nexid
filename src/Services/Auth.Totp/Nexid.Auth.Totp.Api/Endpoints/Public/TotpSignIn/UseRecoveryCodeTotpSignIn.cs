using Nexid.Auth.Totp.Application.Contracts;
using Nexid.Auth.Totp.Application.Features.Public.TotpSignIn;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Totp.Api.Endpoints.Public.TotpSignIn;

/// <summary>POST <c>/api/auth/totp/recovery</c>: Use a recovery code.</summary>
public sealed class UseRecoveryCodeTotpSignIn : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapEdgeGroup("/api/auth/totp");
        group.MapPost("/recovery", (VerifyCodeRequestContracts req, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new UseRecoveryCodeCommandTotpSignIn(req), ct).ToHttpResultAsync());
    }
}
