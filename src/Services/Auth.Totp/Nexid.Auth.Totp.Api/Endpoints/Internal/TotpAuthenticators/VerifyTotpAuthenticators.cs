using Nexid.Auth.Totp.Application.Features.Internal.TotpAuthenticators;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Totp.Api.Endpoints.Internal.TotpAuthenticators;

/// <summary>POST <c>/internal/totp/{userId:guid}/verify</c>: Verify a TOTP code.</summary>
public sealed class VerifyTotpAuthenticators : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal/totp/{userId:guid}");
        group.MapPost("/verify", (Guid userId, TotpCheckRequestContracts req, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new VerifyCommandTotpAuthenticators(userId, req), ct));
    }
}
