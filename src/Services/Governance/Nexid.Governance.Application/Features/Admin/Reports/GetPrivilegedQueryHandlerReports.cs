using Nexid.Auth.Auditing;
using Nexid.Common.Cqrs;
using Nexid.Governance.Application.Services;
using static Nexid.Governance.Application.Features.Admin.AdminReportSupportAdmin;

namespace Nexid.Governance.Application.Features.Admin.Reports;

/// <summary>Handles <see cref="GetPrivilegedQueryReports"/> (GET <c>/api/admin/reports/privileged</c>: Privileged access report).</summary>
public sealed class GetPrivilegedQueryHandlerReports(ComplianceReportService reports, IAuditPublisherAuditing audit) : IQueryHandlerCqrs<GetPrivilegedQueryReports, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(GetPrivilegedQueryReports query, CancellationToken ct)
    {
        var format = query.Format;
        return await Report(format, "privileged-users", await reports.GetPrivilegedUsersAsync(ct), audit, ct);
    }
}
