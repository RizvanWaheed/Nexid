using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Bio.Abstractions;
using Nexid.Bio.Contracts;
using Nexid.Bio.Domain;
using Nexid.Bio.Services;
using Nexid.Common.Cqrs;

namespace Nexid.Bio.Features.Stats;

/// <summary>Handles <see cref="GetQueryStats"/>.</summary>
public sealed class GetQueryHandlerStats([FromKeyedServices(DataSourcesCqrs.Read)] IBiometricDbContextAbstractions db, CurrentModalityService context)
    : IQueryHandlerCqrs<GetQueryStats, OperationStatsContracts>
{
    public async Task<OperationStatsContracts> HandleAsync(GetQueryStats query, CancellationToken ct)
    {
        var ops = db.Operations.AsNoTracking().Where(o => o.OccurredAt >= query.Since);
        return new OperationStatsContracts(
            context.Modality,
            await db.Templates.CountAsync(ct),
            await db.Templates.Select(t => t.SubjectId).Distinct().CountAsync(ct),
            await ops.CountAsync(o => o.Kind == BiometricOperationKindDomain.Enrollment && o.Decision == null, ct),
            await ops.CountAsync(o => o.Kind == BiometricOperationKindDomain.Verification, ct),
            await ops.CountAsync(o => o.Kind == BiometricOperationKindDomain.Verification && o.Decision == MatchDecisionDomain.Match, ct),
            await ops.CountAsync(o => o.Decision == MatchDecisionDomain.Rejected, ct),
            await ops.CountAsync(o => o.Kind == BiometricOperationKindDomain.Identification, ct),
            query.Since);
    }
}
