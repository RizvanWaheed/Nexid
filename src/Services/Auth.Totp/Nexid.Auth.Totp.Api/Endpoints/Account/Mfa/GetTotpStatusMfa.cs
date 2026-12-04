using Nexid.Auth.Totp.Application.Features.Account.Mfa;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Totp.Api.Endpoints.Account.Mfa;

/// <summary>GET <c>/api/account/mfa/totp</c>: Get authenticator app status.</summary>
public sealed class GetTotpStatusMfa : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapUserGroup("/api/account/mfa");
        group.MapGet("/totp", (IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new GetTotpStatusQueryMfa(), ct));
    }
}
