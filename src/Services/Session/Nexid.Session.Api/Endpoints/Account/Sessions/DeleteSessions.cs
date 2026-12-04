using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Session.Application.Features.Account.Sessions;
using Nexid.Common.Hosting;

namespace Nexid.Session.Api.Endpoints.Account.Sessions;

/// <summary>DELETE <c>/api/account/sessions/{id:guid}</c>: Sign out a session.</summary>
public sealed class DeleteSessions : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapUserGroup("/api/account/sessions");
        group.MapDelete("/{id:guid}", (Guid id, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new DeleteCommandSessions(id), ct).ToHttpResultAsync());
    }
}
