using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Services;

namespace Nexid.Directory.Application.Features.Internal.Reports;

/// <summary>Handles <see cref="GetEntitlementsQueryReports"/> (GET <c>/internal/reports/entitlements</c>: Entitlements report data).</summary>
public sealed class GetEntitlementsQueryHandlerReports(EntitlementService entitlements) : IQueryHandlerCqrs<GetEntitlementsQueryReports, List<EntitlementReportRowContracts>>
{
    public Task<List<EntitlementReportRowContracts>> HandleAsync(GetEntitlementsQueryReports query, CancellationToken ct)
    {
        return entitlements.GetEntitlementReportAsync(ct);
    }
}
