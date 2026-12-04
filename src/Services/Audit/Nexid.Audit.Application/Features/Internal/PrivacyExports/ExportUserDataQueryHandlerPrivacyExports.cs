using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Audit.Application.Abstractions;
using Nexid.Common.Cqrs;

namespace Nexid.Audit.Application.Features.Internal.PrivacyExports;

/// <summary>Handles <see cref="ExportUserDataQueryPrivacyExports"/> (GET <c>/internal/privacy/export/{userId:guid}</c>: Export a user's data from this service).</summary>
public sealed class ExportUserDataQueryHandlerPrivacyExports([FromKeyedServices(DataSourcesCqrs.Read)] IAuditDbContextAbstractions db) : IQueryHandlerCqrs<ExportUserDataQueryPrivacyExports, object>
{
    public async Task<object> HandleAsync(ExportUserDataQueryPrivacyExports query, CancellationToken ct)
    {
        var userId = query.UserId;
        var id = userId.ToString();
        return new
        {
            auditTrail = await db.AuditEvents.AsNoTracking().Where(e => e.ActorId == id || e.TargetId == id).OrderByDescending(e => e.Sequence).Take(5000)
                .Select(e => new { e.Timestamp, e.EventType, outcome = e.Outcome.ToString(), e.ActorType, e.TargetType, e.IpAddress, e.UserAgent })
                .ToListAsync(ct),
        };
    }
}
