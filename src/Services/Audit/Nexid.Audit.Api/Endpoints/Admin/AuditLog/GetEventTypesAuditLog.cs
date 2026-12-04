using Nexid.Audit.Application.Features.Admin.AuditLog;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Audit.Api.Endpoints.Admin.AuditLog;

/// <summary>GET <c>/api/admin/audit/event-types</c>: List event types.</summary>
public sealed class GetEventTypesAuditLog : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/audit");
        group.MapGet("/event-types", (IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new GetEventTypesQueryAuditLog(), ct));
    }
}
