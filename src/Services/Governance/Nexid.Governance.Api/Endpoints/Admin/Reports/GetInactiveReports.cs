using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Governance.Application.Features.Admin.Reports;
using Nexid.Common.Hosting;

namespace Nexid.Governance.Api.Endpoints.Admin.Reports;

/// <summary>GET <c>/api/admin/reports/inactive</c>: Inactive users report.</summary>
public sealed class GetInactiveReports : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/reports");
        group.MapGet("/inactive", (int? days, string? format, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new GetInactiveQueryReports(days, format), ct).ToHttpResultAsync());
    }
}
