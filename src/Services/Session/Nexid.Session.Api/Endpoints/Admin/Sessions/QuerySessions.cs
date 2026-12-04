using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Session.Application.Features.Admin.Sessions;
using Nexid.Common.Hosting;

namespace Nexid.Session.Api.Endpoints.Admin.Sessions;

/// <summary>GET <c>/api/admin/sessions</c>: List sessions.</summary>
public sealed class QuerySessions : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/sessions");
        group.MapGet("/", (Guid? userId, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new ListQuerySessions(userId), ct));
    }
}
