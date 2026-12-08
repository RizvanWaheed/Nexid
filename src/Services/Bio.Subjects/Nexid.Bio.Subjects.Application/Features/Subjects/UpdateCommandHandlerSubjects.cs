using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Auditing;
using Nexid.Auth.Messaging;
using Nexid.Auth.SharedKernel;
using Nexid.Bio.Subjects.Application.Abstractions;
using Nexid.Bio.Subjects.Application.Contracts;
using Nexid.Bio.Subjects.Application.Services;
using Nexid.Bio.Domain;
using Nexid.Common.Cqrs;
using Nexid.Common.SharedKernel;

namespace Nexid.Bio.Subjects.Application.Features.Subjects;

/// <summary>Handles <see cref="UpdateCommandSubjects"/>; a status change is replicated to every modality.</summary>
public sealed class UpdateCommandHandlerSubjects(ISubjectsDbContextAbstractions db, IEventPublisherMessaging events, IAuditPublisherAuditing audit, TimeProvider time)
    : ICommandHandlerCqrs<UpdateCommandSubjects, SubjectViewContracts>
{
    public async Task<SubjectViewContracts> HandleAsync(UpdateCommandSubjects command, CancellationToken ct)
    {
        var subject = await db.Subjects.FirstOrDefaultAsync(s => s.Id == command.Id, ct) ?? throw new NotFoundExceptionDomain("Subject");
        var now = time.GetUtcNow();
        if (command.Input.DisplayName is not null) subject.Rename(command.Input.DisplayName, now);
        if (command.Input.Status is { Length: > 0 } raw)
        {
            if (!Enum.TryParse<BiometricSubjectStatusDomain>(raw, ignoreCase: true, out var status) || !Enum.IsDefined(status) || int.TryParse(raw, out _))
                throw new DomainValidationExceptionDomain("Status must be Active or Suspended.");
            if (subject.ChangeStatus(status, now))
            {
                SubjectEventsService.StatusChanged(events, subject, db.CurrentTenantId);
                SubjectEventsService.Audit(audit, "biometric.subject_status_changed", command.Actor, subject, db.CurrentTenantId);
            }
        }
        await db.SaveChangesAsync(ct);
        return SubjectViewContracts.Of(subject);
    }
}
