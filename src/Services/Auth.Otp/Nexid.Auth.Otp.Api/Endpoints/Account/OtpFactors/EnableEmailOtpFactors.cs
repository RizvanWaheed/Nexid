using Microsoft.AspNetCore.Mvc;
using Nexid.Auth.Hosting;
using Nexid.Auth.Otp.Application.Contracts;
using Nexid.Auth.Otp.Application.Features.Account.OtpFactors;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Otp.Api.Endpoints.Account.OtpFactors;

/// <summary>POST <c>/api/account/otp/email</c>: Turn on e-mail codes as a second factor.</summary>
public sealed class EnableEmailOtpFactors : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapUserGroup("/api/account/otp");
        group.MapPost("/email", (IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new EnableEmailCommandOtpFactors(), ct).ToHttpResultAsync());
    }
}
