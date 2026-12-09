using Microsoft.AspNetCore.Mvc;
using Nexid.Auth.Hosting;
using Nexid.Auth.Otp.Application.Contracts;
using Nexid.Auth.Otp.Application.Features.Public.OtpSignIn;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Otp.Api.Endpoints.Public.OtpSignIn;

/// <summary>POST <c>/api/auth/otp/email/verify</c>: Passwordless: sign in with the e-mailed code.</summary>
public sealed class VerifyEmailOtpSignIn : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapEdgeGroup("/api/auth/otp");
        group.MapPost("/email/verify", (EmailVerifyRequestContracts req, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new VerifyEmailCommandOtpSignIn(req), ct).ToHttpResultAsync());
    }
}
