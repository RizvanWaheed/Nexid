using Microsoft.AspNetCore.Mvc;
using Nexid.Auth.Hosting;
using Nexid.Auth.Otp.Application.Contracts;
using Nexid.Auth.Otp.Application.Features.Public.PushDevices;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Otp.Api.Endpoints.Public.PushDevices;

/// <summary>PUT <c>/api/auth/otp/push/devices/{deviceId:guid}/token</c>: Phone app: replace its push token.</summary>
public sealed class UpdateTokenPushDevices : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapEdgeGroup("/api/auth/otp/push");
        group.MapPut("/devices/{deviceId:guid}/token", (Guid deviceId, DeviceTokenRequestContracts req, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new UpdateTokenCommandPushDevices(deviceId, req), ct).ToHttpResultAsync());
    }
}
