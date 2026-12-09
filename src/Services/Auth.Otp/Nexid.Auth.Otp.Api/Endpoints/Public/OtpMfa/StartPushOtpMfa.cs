using Microsoft.AspNetCore.Mvc;
using Nexid.Auth.Hosting;
using Nexid.Auth.Otp.Application.Contracts;
using Nexid.Auth.Otp.Application.Features.Public.OtpMfa;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Otp.Api.Endpoints.Public.OtpMfa;

/// <summary>POST <c>/api/auth/otp/mfa/push/start</c>: Second factor: ask the registered phones for approval.</summary>
public sealed class StartPushOtpMfa : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapEdgeGroup("/api/auth/otp");
        group.MapPost("/mfa/push/start", (PushStartRequestContracts req, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new StartPushCommandOtpMfa(req), ct).ToHttpResultAsync());
    }
}
