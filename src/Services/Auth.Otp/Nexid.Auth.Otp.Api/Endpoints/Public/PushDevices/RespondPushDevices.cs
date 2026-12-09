using Microsoft.AspNetCore.Mvc;
using Nexid.Auth.Hosting;
using Nexid.Auth.Otp.Application.Contracts;
using Nexid.Auth.Otp.Application.Features.Public.PushDevices;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Otp.Api.Endpoints.Public.PushDevices;

/// <summary>POST <c>/api/auth/otp/push/challenges/{challengeId:guid}/respond</c>: Phone app: approve or deny a sign-in.</summary>
public sealed class RespondPushDevices : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapEdgeGroup("/api/auth/otp/push");
        group.MapPost("/challenges/{challengeId:guid}/respond", (Guid challengeId, DeviceRespondRequestContracts req, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new RespondCommandPushDevices(challengeId, req), ct).ToHttpResultAsync());
    }
}
