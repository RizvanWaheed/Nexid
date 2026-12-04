using Nexid.Common.Cqrs;
using Nexid.Governance.Application.Services;

namespace Nexid.Governance.Application.Features.Admin.Reports;

/// <summary>GET <c>/api/admin/reports/summary</c>: Compliance summary.</summary>
public sealed record GetSummaryQueryReports : IQueryCqrs<ComplianceSummaryServices>;
