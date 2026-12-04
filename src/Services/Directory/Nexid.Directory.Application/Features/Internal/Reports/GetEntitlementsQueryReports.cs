using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Directory.Application.Features.Internal.Reports;

/// <summary>GET <c>/internal/reports/entitlements</c>: Entitlements report data.</summary>
public sealed record GetEntitlementsQueryReports : IQueryCqrs<List<EntitlementReportRowContracts>>;
