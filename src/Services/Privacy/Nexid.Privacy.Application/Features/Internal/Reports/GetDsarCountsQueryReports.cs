using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Privacy.Application.Features.Internal.Reports;

/// <summary>GET <c>/internal/reports/dsar-counts</c>: List DSAR counts.</summary>
public sealed record GetDsarCountsQueryReports : IQueryCqrs<DsarCountsDtoContracts>;
