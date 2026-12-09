using Microsoft.AspNetCore.Mvc;
using Nexid.Auth.Hosting;
using Nexid.Auth.Otp.Application.Contracts;
using Nexid.Auth.Otp.Application.Features.Account.OtpFactors;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Otp.Api.Endpoints.Account.OtpFactors;

/// <summary>DELETE <c>/api/account/otp/email</c>: Turn off e-mail codes.</summary>
public sealed class DisableEmailOtpFactors : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapUserGroup("/api/account/otp");
        group.MapDelete("/email", (IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new DisableEmailCommandOtpFactors(), ct).ToHttpResultAsync());
    }
}
