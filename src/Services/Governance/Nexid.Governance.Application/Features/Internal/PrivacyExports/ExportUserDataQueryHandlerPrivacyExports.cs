using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Common.Cqrs;
using Nexid.Governance.Application.Abstractions;

namespace Nexid.Governance.Application.Features.Internal.PrivacyExports;

/// <summary>Handles <see cref="ExportUserDataQueryPrivacyExports"/> (GET <c>/internal/privacy/export/{userId:guid}</c>: Export a user's data from this service).</summary>
public sealed class ExportUserDataQueryHandlerPrivacyExports([FromKeyedServices(DataSourcesCqrs.Read)] IGovernanceDbContextAbstractions db) : IQueryHandlerCqrs<ExportUserDataQueryPrivacyExports, object>
{
    public async Task<object> HandleAsync(ExportUserDataQueryPrivacyExports query, CancellationToken ct)
    {
        var userId = query.UserId;
        return new
        {
            accessRequests = await db.AccessRequests.AsNoTracking().Where(r => r.BeneficiaryId == userId || r.RequesterId == userId)
                .OrderByDescending(r => r.CreatedAt).Take(1000)
                .Select(r => new { r.TargetLabel, status = r.Status.ToString(), r.Justification, r.DurationDays, r.CreatedAt, r.DecidedAt, r.DecisionComment })
                .ToListAsync(ct),
            reviewItems = await db.ReviewItems.AsNoTracking().Where(i => i.UserId == userId).OrderByDescending(i => i.DecidedAt).Take(1000)
                .Select(i => new { i.EntitlementLabel, decision = i.Decision.ToString(), i.DecidedAt, i.Comment })
                .ToListAsync(ct),
        };
    }
}
