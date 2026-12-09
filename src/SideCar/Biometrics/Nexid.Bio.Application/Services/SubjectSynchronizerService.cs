using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Bio.Abstractions;
using Nexid.Bio.Domain;

namespace Nexid.Bio.Services;

/// <summary>
/// Applies subject lifecycle changes from the registry. Idempotent and order-tolerant; erasure deletes every template
/// of the subject in this modality and publishes <c>BiometricRemoved</c> so the sign-in service drops the factor.
/// </summary>
public sealed class SubjectSynchronizerService(
    IBiometricDbContextAbstractions db,
    CurrentModalityService modality,
    IGalleryCacheAbstractions gallery,
    OperationLogService operations,
    IEventPublisherMessaging events,
    ILogger<SubjectSynchronizerService> logger)
{
    public async Task ApplyAsync(Guid tenantId, Guid subjectId, string externalId, Guid? userId, BiometricSubjectStatusDomain status, DateTimeOffset version, CancellationToken ct)
    {
        var replica = await db.SubjectReplicas.IgnoreQueryFilters().FirstOrDefaultAsync(s => s.TenantId == tenantId && s.SubjectId == subjectId, ct);
        if (replica is null)
        {
            replica = SubjectReplica.Create(subjectId, externalId, userId, status, version);
            replica.TenantId = tenantId;
            db.SubjectReplicas.Add(replica);
        }
        else if (!replica.Apply(externalId, userId, status, version))
        {
            logger.LogDebug("Ignoring stale change for subject {SubjectId}", subjectId);
            return;
        }
        await db.SaveChangesAsync(ct);
        gallery.Invalidate(tenantId);
    }

    public async Task<int> EraseAsync(Guid tenantId, Guid subjectId, DateTimeOffset version, string actor, CancellationToken ct)
    {
        var replica = await db.SubjectReplicas.IgnoreQueryFilters().FirstOrDefaultAsync(s => s.TenantId == tenantId && s.SubjectId == subjectId, ct);
        if (replica is null)
        {
            // Tombstone even if this service never saw the subject, so a late "registered" event cannot recreate it.
            replica = SubjectReplica.Create(subjectId, SubjectReplica.ErasedExternalId, null, BiometricSubjectStatusDomain.Suspended, version);
            replica.TenantId = tenantId;
            db.SubjectReplicas.Add(replica);
        }
        replica.MarkDeleted(version);
        var templates = await db.Templates.IgnoreQueryFilters().Where(t => t.TenantId == tenantId && t.SubjectId == subjectId).ToListAsync(ct);
        db.Templates.RemoveRange(templates);
        operations.Record(BiometricOperationKindDomain.SubjectErased, actor, subjectId, reasonCode: $"erased.{templates.Count}", tenantId: tenantId);
        if (templates.Count > 0)
            events.Enqueue(new BiometricRemovedEvents(subjectId, replica.UserId, modality.Route.Slug, 0) { TenantId = tenantId });
        await db.SaveChangesAsync(ct);
        gallery.Invalidate(tenantId);
        logger.LogInformation("Erased {Count} {Modality} template(s) of subject {SubjectId}", templates.Count, modality.Modality, subjectId);
        return templates.Count;
    }
}
