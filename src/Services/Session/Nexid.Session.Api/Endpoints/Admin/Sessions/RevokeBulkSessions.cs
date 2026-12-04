using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Session.Application.Contracts;
using Nexid.Session.Application.Features.Admin.Sessions;
using Nexid.Common.Hosting;

namespace Nexid.Session.Api.Endpoints.Admin.Sessions;

/// <summary>POST <c>/api/admin/sessions/revoke</c>: Revoke sessions in bulk.</summary>
public sealed class RevokeBulkSessions : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/sessions");
        group.MapPost("/revoke", (BulkRevokeRequestContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new RevokeBulkCommandSessions(input), ct).ToHttpResultAsync());
    }
}
