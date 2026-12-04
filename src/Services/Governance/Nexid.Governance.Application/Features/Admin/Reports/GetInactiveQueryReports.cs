using Nexid.Common.Cqrs;

namespace Nexid.Governance.Application.Features.Admin.Reports;

/// <summary>GET <c>/api/admin/reports/inactive</c>: Inactive users report.</summary>
public sealed record GetInactiveQueryReports(int? Days, string? Format) : IQueryCqrs<OutcomeCqrs>;
