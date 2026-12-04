using Nexid.Auth.Auditing;
using Nexid.Common.Cqrs;
using Nexid.Governance.Application.Services;
using static Nexid.Governance.Application.Features.Admin.AdminReportSupportAdmin;

namespace Nexid.Governance.Application.Features.Admin.Reports;

/// <summary>Handles <see cref="GetInactiveQueryReports"/> (GET <c>/api/admin/reports/inactive</c>: Inactive users report).</summary>
public sealed class GetInactiveQueryHandlerReports(ComplianceReportService reports, IAuditPublisherAuditing audit) : IQueryHandlerCqrs<GetInactiveQueryReports, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(GetInactiveQueryReports query, CancellationToken ct)
    {
        var days = query.Days;
        var format = query.Format;
        return await Report(format, $"inactive-{days ?? 90}d", await reports.GetInactiveUsersAsync(days ?? 90, ct), audit, ct);
    }
}
