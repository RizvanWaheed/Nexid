using Microsoft.AspNetCore.Mvc;
using Nexid.Auth.Hosting;
using Nexid.Auth.Otp.Application.Contracts;
using Nexid.Auth.Otp.Application.Features.Account.OtpFactors;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Otp.Api.Endpoints.Account.OtpFactors;

/// <summary>POST <c>/api/account/otp/push/activations</c>: Create a code (QR) to register a phone for push approval.</summary>
public sealed class CreateActivationOtpFactors : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapUserGroup("/api/account/otp");
        group.MapPost("/push/activations", (IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new CreateActivationCommandOtpFactors(), ct).ToHttpResultAsync());
    }
}
