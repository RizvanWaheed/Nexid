using Nexid.Audit.Application.Features.Admin.AuditLog;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Audit.Api.Endpoints.Admin.AuditLog;

/// <summary>GET <c>/api/admin/audit/verify</c>: Verify the audit hash chain.</summary>
public sealed class VerifyChainAuditLog : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/audit");
        group.MapGet("/verify", (IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new VerifyChainQueryAuditLog(), ct));
    }
}
