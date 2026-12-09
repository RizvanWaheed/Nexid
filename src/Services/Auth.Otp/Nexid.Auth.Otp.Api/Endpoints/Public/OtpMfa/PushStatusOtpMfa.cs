using Microsoft.AspNetCore.Mvc;
using Nexid.Auth.Hosting;
using Nexid.Auth.Otp.Application.Contracts;
using Nexid.Auth.Otp.Application.Features.Public.OtpMfa;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Otp.Api.Endpoints.Public.OtpMfa;

/// <summary>POST <c>/api/auth/otp/mfa/push/status</c>: Second factor: poll a push approval.</summary>
public sealed class PushStatusOtpMfa : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapEdgeGroup("/api/auth/otp");
        group.MapPost("/mfa/push/status", (PushStatusRequestContracts req, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new PushStatusCommandOtpMfa(req), ct).ToHttpResultAsync());
    }
}
