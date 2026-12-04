using Nexid.Auth.Auditing;
using Nexid.Common.Cqrs;
using Nexid.Governance.Application.Services;
using static Nexid.Governance.Application.Features.Admin.AdminReportSupportAdmin;

namespace Nexid.Governance.Application.Features.Admin.Reports;

/// <summary>Handles <see cref="GetEntitlementsQueryReports"/> (GET <c>/api/admin/reports/entitlements</c>: Entitlement report).</summary>
public sealed class GetEntitlementsQueryHandlerReports(ComplianceReportService reports, IAuditPublisherAuditing audit) : IQueryHandlerCqrs<GetEntitlementsQueryReports, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(GetEntitlementsQueryReports query, CancellationToken ct)
    {
        var format = query.Format;
        return await Report(format, "entitlements", await reports.GetEntitlementsAsync(ct), audit, ct);
    }
}
