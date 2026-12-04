using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Messaging.Events;
using Nexid.Auth.Tenancy;
using Nexid.Audit.Application.Abstractions;
using Nexid.Audit.Domain;

namespace Nexid.Audit.Application.Services;

/// <summary>
/// Appends to a tenant's hash chain inside a transaction (optimistically serialised per tenant) and enqueues SIEM webhook
/// deliveries in the same transaction. Replays of the same integration event are ignored (unique SourceEventId).
/// </summary>
public sealed class AuditWriterServices(IAuditDbContextAbstractions db, ITenantDirectoryTenancy tenants)
{
    /// <summary>Chain for facts without a tenant (e.g. anonymous sign-up attempts).</summary>
    public static readonly Guid PlatformTenant = Guid.Empty;

    public async Task<AuditEvent?> AppendAsync(AuditRecordedEvents e, Guid? onlySubscriptionId = null, CancellationToken ct = default)
    {
        var tenantId = e.TenantId ?? PlatformTenant;
        var siemEnabled = tenantId != PlatformTenant && (await tenants.GetByIdAsync(tenantId, ct))?.Limits.SiemWebhooks == true;

        // Optimistic, engine-neutral serialisation of the chain: (TenantId, Sequence) and SourceEventId are unique, so a
        // concurrent append of the same tenant fails on commit and is retried against the new chain head.
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return await db.Database.CreateExecutionStrategy().ExecuteAsync(token => AppendOnceAsync(e, tenantId, siemEnabled, onlySubscriptionId, token), ct);
            }
            catch (DbUpdateException) when (attempt < MaxAttempts)
            {
                db.ChangeTracker.Clear();
                await Task.Delay(TimeSpan.FromMilliseconds(Random.Shared.Next(5, 25 * attempt)), ct);
            }
        }
    }

    private const int MaxAttempts = 8;

    private async Task<AuditEvent?> AppendOnceAsync(AuditRecordedEvents e, Guid tenantId, bool siemEnabled, Guid? onlySubscriptionId, CancellationToken ct)
    {
        db.ChangeTracker.Clear(); // a retried attempt must not re-insert the entities of the failed one
        await using var tx = await db.Database.BeginTransactionAsync(ct);

        if (await db.AuditEvents.IgnoreQueryFilters().AnyAsync(a => a.SourceEventId == e.EventId, ct)) return null;

        var last = await db.AuditEvents.IgnoreQueryFilters().AsNoTracking().Where(a => a.TenantId == tenantId).OrderByDescending(a => a.Sequence)
            .Select(a => new { a.Sequence, a.Hash }).FirstOrDefaultAsync(ct);

        var ev = new AuditEvent
        {
            TenantId = tenantId,
            Sequence = (last?.Sequence ?? 0) + 1,
            Timestamp = AuditChainServices.Normalize(e.OccurredAt),
            SourceEventId = e.EventId,
            Service = Truncate(e.Service, 64)!,
            EventType = Truncate(e.EventType, 128)!,
            Outcome = e.Outcome,
            ActorType = Truncate(e.ActorType, 32),
            ActorId = Truncate(e.ActorId, 128),
            ActorDisplay = Truncate(e.ActorDisplay, 256),
            TargetType = Truncate(e.TargetType, 64),
            TargetId = Truncate(e.TargetId, 128),
            IpAddress = Truncate(e.IpAddress, 64),
            UserAgent = Truncate(e.UserAgent, 512),
            CorrelationId = Truncate(e.CorrelationId, 64),
            SessionId = Truncate(e.SessionId, 64),
            Data = e.Data,
            PreviousHash = last?.Hash ?? AuditChainServices.Genesis,
        };
        ev.Hash = AuditChainServices.ComputeHash(ev);
        db.AuditEvents.Add(ev);

        if (siemEnabled)
        {
            var subscriptions = await db.WebhookSubscriptions.IgnoreQueryFilters().Where(s => s.TenantId == tenantId && s.Enabled).ToListAsync(ct);
            foreach (var subscription in subscriptions.Where(s => onlySubscriptionId is null ? s.Matches(ev.EventType) : s.Id == onlySubscriptionId))
                db.WebhookDeliveries.Add(new WebhookDelivery { TenantId = tenantId, SubscriptionId = subscription.Id, AuditEvent = ev, NextAttemptAt = ev.Timestamp });
        }

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return ev;
    }

    private static string? Truncate(string? value, int max) => string.IsNullOrEmpty(value) ? value : value.Length <= max ? value : value[..max];
}
