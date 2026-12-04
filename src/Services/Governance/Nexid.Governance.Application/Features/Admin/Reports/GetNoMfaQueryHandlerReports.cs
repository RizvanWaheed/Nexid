using Nexid.Auth.Auditing;
using Nexid.Common.Cqrs;
using Nexid.Governance.Application.Services;
using static Nexid.Governance.Application.Features.Admin.AdminReportSupportAdmin;

namespace Nexid.Governance.Application.Features.Admin.Reports;

/// <summary>Handles <see cref="GetNoMfaQueryReports"/> (GET <c>/api/admin/reports/no-mfa</c>: Users without MFA report).</summary>
public sealed class GetNoMfaQueryHandlerReports(ComplianceReportService reports, IAuditPublisherAuditing audit) : IQueryHandlerCqrs<GetNoMfaQueryReports, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(GetNoMfaQueryReports query, CancellationToken ct)
    {
        var format = query.Format;
        return await Report(format, "users-without-mfa", await reports.GetUsersWithoutMfaAsync(ct), audit, ct);
    }
}
