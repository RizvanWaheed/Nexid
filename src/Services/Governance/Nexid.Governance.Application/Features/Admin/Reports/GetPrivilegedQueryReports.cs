using Nexid.Common.Cqrs;

namespace Nexid.Governance.Application.Features.Admin.Reports;

/// <summary>GET <c>/api/admin/reports/privileged</c>: Privileged access report.</summary>
public sealed record GetPrivilegedQueryReports(string? Format) : IQueryCqrs<OutcomeCqrs>;
