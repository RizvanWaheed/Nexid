using Nexid.Common.Cqrs;

namespace Nexid.Governance.Application.Features.Admin.Reports;

/// <summary>GET <c>/api/admin/reports/entitlements</c>: Entitlement report.</summary>
public sealed record GetEntitlementsQueryReports(string? Format) : IQueryCqrs<OutcomeCqrs>;
