using Nexid.Audit.Application.Features.Admin.AuditLog;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Auth.SharedKernel;
using Nexid.Common.Hosting;

namespace Nexid.Audit.Api.Endpoints.Admin.AuditLog;

/// <summary>GET <c>/api/admin/audit</c>: Search the audit log.</summary>
public sealed class QueryAuditLog : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/audit");
        group.MapGet("/", (string? type, string? actor, string? target, AuditOutcomeDomain? outcome, DateTimeOffset? from, DateTimeOffset? to, string? search, int? page, int? pageSize, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new ListQueryAuditLog(type, actor, target, outcome, from, to, search, page, pageSize), ct));
    }
}
