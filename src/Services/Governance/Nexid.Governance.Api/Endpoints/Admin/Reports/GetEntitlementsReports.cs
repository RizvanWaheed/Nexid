using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Governance.Application.Features.Admin.Reports;
using Nexid.Common.Hosting;

namespace Nexid.Governance.Api.Endpoints.Admin.Reports;

/// <summary>GET <c>/api/admin/reports/entitlements</c>: Entitlement report.</summary>
public sealed class GetEntitlementsReports : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/reports");
        group.MapGet("/entitlements", (string? format, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new GetEntitlementsQueryReports(format), ct).ToHttpResultAsync());
    }
}
