using Nexid.Common.Cqrs;
using Nexid.Governance.Application.Services;

namespace Nexid.Governance.Application.Features.Admin.Reports;

/// <summary>Handles <see cref="GetSummaryQueryReports"/> (GET <c>/api/admin/reports/summary</c>: Compliance summary).</summary>
public sealed class GetSummaryQueryHandlerReports(ComplianceReportService reports) : IQueryHandlerCqrs<GetSummaryQueryReports, ComplianceSummaryServices>
{
    public Task<ComplianceSummaryServices> HandleAsync(GetSummaryQueryReports query, CancellationToken ct)
    {
        return reports.GetSummaryAsync(ct);
    }
}
