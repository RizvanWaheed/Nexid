using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Governance.Application.Features.Admin.Reports;
using Nexid.Common.Hosting;

namespace Nexid.Governance.Api.Endpoints.Admin.Reports;

/// <summary>GET <c>/api/admin/reports/summary</c>: Compliance summary.</summary>
public sealed class GetSummaryReports : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/reports");
        group.MapGet("/summary", (IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new GetSummaryQueryReports(), ct));
    }
}
