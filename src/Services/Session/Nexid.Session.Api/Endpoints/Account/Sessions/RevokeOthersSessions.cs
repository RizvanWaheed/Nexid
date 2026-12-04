using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Session.Application.Features.Account.Sessions;
using Nexid.Common.Hosting;

namespace Nexid.Session.Api.Endpoints.Account.Sessions;

/// <summary>POST <c>/api/account/sessions/revoke-others</c>: Sign out all other sessions.</summary>
public sealed class RevokeOthersSessions : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapUserGroup("/api/account/sessions");
        group.MapPost("/revoke-others", (IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new RevokeOthersCommandSessions(), ct));
    }
}
