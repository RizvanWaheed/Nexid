using Nexid.Audit.Application.Features.Internal.Reports;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Audit.Api.Endpoints.Internal.Reports;

/// <summary>GET <c>/internal/reports/audit-counts</c>: List audit counts.</summary>
public sealed class GetAuditCountsReports : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal");
        group.MapGet("/reports/audit-counts", (IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new GetAuditCountsQueryReports(), ct));
    }
}
