using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Audit.Application.Features.Internal.Reports;

/// <summary>GET <c>/internal/reports/audit-counts</c>: List audit counts.</summary>
public sealed record GetAuditCountsQueryReports : IQueryCqrs<AuditCountsDtoContracts>;
