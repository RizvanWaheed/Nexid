using Nexid.Auth.Totp.Application.Features.Account.Mfa;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Totp.Api.Endpoints.Account.Mfa;

/// <summary>DELETE <c>/api/account/mfa/totp</c>: Remove the authenticator app.</summary>
public sealed class DisableTotpMfa : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapUserGroup("/api/account/mfa");
        group.MapDelete("/totp", (IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new DisableTotpCommandMfa(), ct).ToHttpResultAsync());
    }
}
