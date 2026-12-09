using Microsoft.AspNetCore.Mvc;
using Nexid.Auth.Hosting;
using Nexid.Auth.Otp.Application.Contracts;
using Nexid.Auth.Otp.Application.Features.Public.OtpSignIn;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Otp.Api.Endpoints.Public.OtpSignIn;

/// <summary>POST <c>/api/auth/otp/email/start</c>: Passwordless: e-mail a sign-in link or code.</summary>
public sealed class StartEmailOtpSignIn : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapEdgeGroup("/api/auth/otp");
        group.MapPost("/email/start", (EmailStartRequestContracts req, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new StartEmailCommandOtpSignIn(req), ct).ToHttpResultAsync());
    }
}
