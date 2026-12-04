using Microsoft.EntityFrameworkCore;
using Nexid.Audit.Application.Abstractions;
using Nexid.Audit.Domain;
using Nexid.Auth.SharedKernel;

namespace Nexid.Audit.Application.Features.Admin;

/// <summary>Immutable audit log: query, CSV export, event types and chain verification.</summary>
public static class AdminAuditSupportAdmin
{
    public static IQueryable<AuditEvent> Filter(IAuditDbContextAbstractions db, string? type, string? actor, string? target, AuditOutcomeDomain? outcome, DateTimeOffset? from,
        DateTimeOffset? to, string? search)
    {
        var q = db.AuditEvents.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(type)) q = q.Where(e => e.EventType.StartsWith(type.Trim()));
        if (!string.IsNullOrWhiteSpace(actor)) q = q.Where(e => e.ActorId == actor.Trim() || e.ActorDisplay == actor.Trim());
        if (!string.IsNullOrWhiteSpace(target)) q = q.Where(e => e.TargetId == target.Trim());
        if (outcome is not null) q = q.Where(e => e.Outcome == outcome);
        if (from is not null) q = q.Where(e => e.Timestamp >= from);
        if (to is not null) q = q.Where(e => e.Timestamp <= to);
        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(e => EF.Functions.Like((e.Data ?? "").ToLower(), ($"%{search.Trim()}%").ToLower()) || EF.Functions.Like((e.IpAddress ?? "").ToLower(), ($"%{search.Trim()}%").ToLower()));
        return q;
    }
}
