using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Nexid.Auth.Auditing;
using Nexid.Auth.Messaging;
using Nexid.Auth.SharedKernel;
using Nexid.Bio.Domain;
using Nexid.Bio.Subjects.Application.Abstractions;
using Nexid.Common.SharedKernel;

namespace Nexid.Bio.Subjects.Application.Services;

/// <summary>Deletion and suspension shared by the API, the console and the user-lifecycle event handlers.</summary>
public sealed class SubjectLifecycleService(ISubjectsDbContextAbstractions db, IEventPublisherMessaging events, IAuditPublisherAuditing audit, TimeProvider time,
    ILogger<SubjectLifecycleService> logger)
{
    /// <summary>Deletes a subject (by id, or the subject of <paramref name="userId"/>) and publishes the erasure.</summary>
    public async Task<bool> DeleteAsync(Guid? id, Guid? userId, string actor, bool required, CancellationToken ct, Guid? tenantId = null)
    {
        var subjects = db.Subjects.AsQueryable();
        if (tenantId is Guid tid) subjects = subjects.IgnoreQueryFilters().Where(s => s.TenantId == tid);
        var subject = id is Guid sid
            ? await subjects.FirstOrDefaultAsync(s => s.Id == sid, ct)
            : await subjects.FirstOrDefaultAsync(s => s.UserId == userId, ct);
        if (subject is null) return required ? throw new NotFoundExceptionDomain("Subject") : false;
        var tenant = subject.TenantId;
        db.Subjects.Remove(subject);
        SubjectEventsService.Deleted(events, subject, time.GetUtcNow(), tenant);
        SubjectEventsService.Audit(audit, "biometric.subject_deleted", actor, subject, tenant);
        await db.SaveChangesAsync(ct);
        logger.LogInformation("Biometric subject {SubjectId} deleted; every modality erases its templates", subject.Id);
        return true;
    }

    /// <summary>Suspends or reactivates the subject of a user (follows the account status).</summary>
    public async Task SetUserStatusAsync(Guid userId, Guid tenantId, bool active, string actor, CancellationToken ct)
    {
        var subject = await db.Subjects.IgnoreQueryFilters().FirstOrDefaultAsync(s => s.TenantId == tenantId && s.UserId == userId, ct);
        if (subject is null) return;
        if (!subject.ChangeStatus(active ? BiometricSubjectStatusDomain.Active : BiometricSubjectStatusDomain.Suspended, time.GetUtcNow())) return;
        SubjectEventsService.StatusChanged(events, subject, tenantId);
        SubjectEventsService.Audit(audit, "biometric.subject_status_changed", actor, subject, tenantId);
        await db.SaveChangesAsync(ct);
    }
}
