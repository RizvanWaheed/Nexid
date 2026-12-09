using Microsoft.AspNetCore.Mvc;
using Nexid.Auth.Hosting;
using Nexid.Auth.Otp.Application.Contracts;
using Nexid.Auth.Otp.Application.Features.Account.OtpFactors;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Otp.Api.Endpoints.Account.OtpFactors;

/// <summary>DELETE <c>/api/account/otp/push/devices/{deviceId:guid}</c>: Remove a phone registered for push approval.</summary>
public sealed class RemoveDeviceOtpFactors : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapUserGroup("/api/account/otp");
        group.MapDelete("/push/devices/{deviceId:guid}", (Guid deviceId, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new RemoveDeviceCommandOtpFactors(deviceId), ct).ToHttpResultAsync());
    }
}
