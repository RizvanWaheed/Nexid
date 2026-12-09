using Microsoft.AspNetCore.Mvc;
using Nexid.Auth.Hosting;
using Nexid.Auth.Otp.Application.Contracts;
using Nexid.Auth.Otp.Application.Features.Public.OtpMfa;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Otp.Api.Endpoints.Public.OtpMfa;

/// <summary>POST <c>/api/auth/otp/mfa/verify</c>: Second factor: verify an e-mail or SMS code.</summary>
public sealed class VerifyOtpMfa : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapEdgeGroup("/api/auth/otp");
        group.MapPost("/mfa/verify", (MfaVerifyRequestContracts req, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new VerifyCommandOtpMfa(req), ct).ToHttpResultAsync());
    }
}
