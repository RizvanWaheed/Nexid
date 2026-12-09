using Microsoft.AspNetCore.Mvc;
using Nexid.Auth.Hosting;
using Nexid.Auth.Otp.Application.Contracts;
using Nexid.Auth.Otp.Application.Features.Account.OtpFactors;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Otp.Api.Endpoints.Account.OtpFactors;

/// <summary>DELETE <c>/api/account/otp/sms</c>: Remove the phone number.</summary>
public sealed class RemoveSmsOtpFactors : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapUserGroup("/api/account/otp");
        group.MapDelete("/sms", (IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new RemoveSmsCommandOtpFactors(), ct).ToHttpResultAsync());
    }
}
