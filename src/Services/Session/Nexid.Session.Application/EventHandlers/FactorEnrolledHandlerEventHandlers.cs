using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Session.Application.Abstractions;
using Nexid.Session.Domain;

namespace Nexid.Session.Application.EventHandlers;

public sealed class FactorEnrolledHandlerEventHandlers(ISessionDbContextAbstractions db) : EventHandlerMessaging<FactorEnrolledEvents>
{
    protected override async Task HandleAsync(FactorEnrolledEvents e, CancellationToken ct)
    {
        if (e.TenantId is not Guid tenantId) return;
        if (await db.UserFactors.IgnoreQueryFilters().AnyAsync(f => f.UserId == e.UserId && f.Method == e.Method, ct)) return;
        db.UserFactors.Add(new UserFactor { UserId = e.UserId, Method = e.Method, TenantId = tenantId, EnrolledAt = e.OccurredAt });
        await db.SaveChangesAsync(ct);
    }
}
