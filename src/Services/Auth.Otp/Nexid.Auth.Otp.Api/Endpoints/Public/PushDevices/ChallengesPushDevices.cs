using Microsoft.AspNetCore.Mvc;
using Nexid.Auth.Hosting;
using Nexid.Auth.Otp.Application.Contracts;
using Nexid.Auth.Otp.Application.Features.Public.PushDevices;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Otp.Api.Endpoints.Public.PushDevices;

/// <summary>GET <c>/api/auth/otp/push/devices/{deviceId:guid}/challenges</c>: Phone app: pending approval requests (signed: <c>challenges\n{deviceId}\n{timestamp}</c>).</summary>
public sealed class ChallengesPushDevices : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapEdgeGroup("/api/auth/otp/push");
        group.MapGet("/devices/{deviceId:guid}/challenges", (Guid deviceId, [FromHeader(Name = "X-Nexid-Device-Timestamp")] long timestamp, [FromHeader(Name = "X-Nexid-Device-Signature")] string? signature, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new ChallengesCommandPushDevices(deviceId, timestamp, signature), ct));
    }
}
