using Nexid.Common.Cqrs;

namespace Nexid.Governance.Application.Features.Admin.Reports;

/// <summary>GET <c>/api/admin/reports/no-mfa</c>: Users without MFA report.</summary>
public sealed record GetNoMfaQueryReports(string? Format) : IQueryCqrs<OutcomeCqrs>;
