using Microsoft.AspNetCore.Mvc;
using Nexid.Auth.Hosting;
using Nexid.Auth.Otp.Application.Contracts;
using Nexid.Auth.Otp.Application.Features.Public.OtpSignIn;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Otp.Api.Endpoints.Public.OtpSignIn;

/// <summary>POST <c>/api/auth/otp/link/redeem</c>: Passwordless: sign in with a magic link.</summary>
public sealed class RedeemLinkOtpSignIn : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapEdgeGroup("/api/auth/otp");
        group.MapPost("/link/redeem", (LinkRedeemRequestContracts req, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new RedeemLinkCommandOtpSignIn(req), ct).ToHttpResultAsync());
    }
}
