using Nexid.Auth.Totp.Application.Features.Internal.TotpAuthenticators;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Totp.Api.Endpoints.Internal.TotpAuthenticators;

/// <summary>GET <c>/internal/totp/{userId:guid}/enabled</c>: Is the authenticator app enabled.</summary>
public sealed class IsEnabledTotpAuthenticators : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal/totp/{userId:guid}");
        group.MapGet("/enabled", (Guid userId, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new IsEnabledQueryTotpAuthenticators(userId), ct));
    }
}
