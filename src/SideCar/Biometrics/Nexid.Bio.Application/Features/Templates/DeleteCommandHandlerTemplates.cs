using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Bio.Abstractions;
using Nexid.Bio.Domain;
using Nexid.Bio.Services;
using Nexid.Common.Cqrs;

namespace Nexid.Bio.Features.Templates;

/// <summary>Handles <see cref="DeleteCommandTemplates"/>.</summary>
public sealed class DeleteCommandHandlerTemplates(IBiometricDbContextAbstractions db, CurrentModalityService context, IGalleryCacheAbstractions gallery,
    OperationLogService operations, IEventPublisherMessaging events) : ICommandHandlerCqrs<DeleteCommandTemplates, UnitCqrs>
{
    public async Task<UnitCqrs> HandleAsync(DeleteCommandTemplates command, CancellationToken ct)
    {
        var template = await db.Templates.FirstOrDefaultAsync(t => t.SubjectId == command.SubjectId && t.Id == command.TemplateId, ct)
                       ?? throw new BiometricNotFoundExceptionDomain(ReasonCodesDomain.TemplateNotFound, $"Template '{command.TemplateId}' was not found for this subject.");
        db.Templates.Remove(template);
        var remaining = await db.Templates.CountAsync(t => t.SubjectId == command.SubjectId && t.Id != command.TemplateId, ct);
        var userId = await db.SubjectReplicas.Where(s => s.SubjectId == command.SubjectId).Select(s => s.UserId).FirstOrDefaultAsync(ct);
        operations.Record(BiometricOperationKindDomain.TemplateDeleted, command.Actor, command.SubjectId);
        events.Enqueue(new BiometricRemovedEvents(command.SubjectId, userId, context.Route.Slug, remaining) { TenantId = db.CurrentTenantId });
        await db.SaveChangesAsync(ct);
        gallery.Invalidate(db.CurrentTenantId);
        return UnitCqrs.Value;
    }
}
