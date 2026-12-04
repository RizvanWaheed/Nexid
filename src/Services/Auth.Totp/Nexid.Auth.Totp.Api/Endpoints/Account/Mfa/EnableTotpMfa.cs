using Nexid.Auth.Totp.Application.Contracts;
using Nexid.Auth.Totp.Application.Features.Account.Mfa;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Totp.Api.Endpoints.Account.Mfa;

/// <summary>POST <c>/api/account/mfa/totp/enable</c>: Confirm and enable the authenticator app.</summary>
public sealed class EnableTotpMfa : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapUserGroup("/api/account/mfa");
        group.MapPost("/totp/enable", (EnableTotpRequestContracts req, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new EnableTotpCommandMfa(req), ct));
    }
}
