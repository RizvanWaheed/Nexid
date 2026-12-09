using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Bio.Abstractions;
using Nexid.Bio.Domain;
using Nexid.Bio.Services;
using Nexid.Common.Cqrs;

namespace Nexid.Bio.Features.Subjects;

/// <summary>Handles <see cref="EraseCommandSubjects"/>. Unlike a registry deletion, the replica stays (no tombstone).</summary>
public sealed class EraseCommandHandlerSubjects(IBiometricDbContextAbstractions db, CurrentModalityService context, IGalleryCacheAbstractions gallery,
    OperationLogService operations, IEventPublisherMessaging events) : ICommandHandlerCqrs<EraseCommandSubjects, int>
{
    public async Task<int> HandleAsync(EraseCommandSubjects command, CancellationToken ct)
    {
        var templates = await db.Templates.Where(t => t.SubjectId == command.SubjectId).ToListAsync(ct);
        if (templates.Count == 0) return 0;
        db.Templates.RemoveRange(templates);
        var userId = await db.SubjectReplicas.Where(s => s.SubjectId == command.SubjectId).Select(s => s.UserId).FirstOrDefaultAsync(ct);
        operations.Record(BiometricOperationKindDomain.SubjectErased, command.Actor, command.SubjectId, reasonCode: $"erased.{templates.Count}");
        events.Enqueue(new BiometricRemovedEvents(command.SubjectId, userId, context.Route.Slug, 0) { TenantId = db.CurrentTenantId });
        await db.SaveChangesAsync(ct);
        gallery.Invalidate(db.CurrentTenantId);
        return templates.Count;
    }
}
