using Nexid.Bio.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Bio.Features.Stats;

/// <summary>Template and operation counts of the tenant in this modality since <paramref name="Since"/>.</summary>
public sealed record GetQueryStats(DateTimeOffset Since) : IQueryCqrs<OperationStatsContracts>;
