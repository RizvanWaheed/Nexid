using Nexid.Audit.Application.Features.Admin.AuditLog;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Auth.SharedKernel;
using Nexid.Common.Hosting;

namespace Nexid.Audit.Api.Endpoints.Admin.AuditLog;

/// <summary>GET <c>/api/admin/audit/export</c>: Export the audit log.</summary>
public sealed class ExportAuditLog : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/audit");
        group.MapGet("/export", (string? type, string? actor, string? target, AuditOutcomeDomain? outcome, DateTimeOffset? from, DateTimeOffset? to, string? search, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new ExportQueryAuditLog(type, actor, target, outcome, from, to, search), ct).ToHttpResultAsync());
    }
}
