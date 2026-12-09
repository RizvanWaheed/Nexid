using Microsoft.AspNetCore.Mvc;
using Nexid.Auth.Hosting;
using Nexid.Auth.Otp.Application.Contracts;
using Nexid.Auth.Otp.Application.Features.Public.PushDevices;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Otp.Api.Endpoints.Public.PushDevices;

/// <summary>POST <c>/api/auth/otp/push/devices/activate</c>: Phone app: register with an activation code.</summary>
public sealed class ActivatePushDevices : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapEdgeGroup("/api/auth/otp/push");
        group.MapPost("/devices/activate", (DeviceActivateRequestContracts req, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new ActivateCommandPushDevices(req), ct).ToHttpResultAsync());
    }
}
