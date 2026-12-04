using Nexid.Auth.Totp.Application.Features.Account.Mfa;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Totp.Api.Endpoints.Account.Mfa;

/// <summary>POST <c>/api/account/mfa/totp/setup</c>: Start authenticator app set-up.</summary>
public sealed class SetupTotpMfa : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapUserGroup("/api/account/mfa");
        group.MapPost("/totp/setup", (IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new SetupTotpCommandMfa(), ct));
    }
}
