using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Auditing;
using Nexid.Auth.Clients;
using Nexid.Auth.Messaging;
using Nexid.Auth.SharedKernel;
using Nexid.Bio.Subjects.Application.Abstractions;
using Nexid.Bio.Subjects.Application.Contracts;
using Nexid.Bio.Subjects.Application.Services;
using Nexid.Bio.Domain;
using Nexid.Bio.Subjects.Domain;
using Nexid.Common.Cqrs;
using Nexid.Common.SharedKernel;

namespace Nexid.Bio.Subjects.Application.Features.Subjects;

/// <summary>Handles <see cref="EnsureForUserCommandSubjects"/>. Refuses suspended subjects.</summary>
public sealed class EnsureForUserCommandHandlerSubjects(ISubjectsDbContextAbstractions db, IDirectoryClientClientContracts directory, IEventPublisherMessaging events,
    IAuditPublisherAuditing audit, TimeProvider time) : ICommandHandlerCqrs<EnsureForUserCommandSubjects, SubjectViewContracts>
{
    public async Task<SubjectViewContracts> HandleAsync(EnsureForUserCommandSubjects command, CancellationToken ct)
    {
        var existing = await db.Subjects.FirstOrDefaultAsync(s => s.Id == command.UserId, ct);
        if (existing is not null)
        {
            if (existing.UserId != command.UserId) throw new ConflictExceptionDomain("The subject id is taken by another subject.", "subject_conflict");
            if (existing.Status != BiometricSubjectStatusDomain.Active)
                throw new ForbiddenExceptionDomain("Biometrics are suspended for this account. Contact your administrator.");
            return SubjectViewContracts.Of(existing);
        }
        var user = await directory.GetUserAsync(command.UserId, ct) ?? throw new NotFoundExceptionDomain("User");
        var subject = BiometricSubject.ForUser(command.UserId, user.DisplayName, time.GetUtcNow());
        db.Subjects.Add(subject);
        SubjectEventsService.Registered(events, subject, db.CurrentTenantId);
        SubjectEventsService.Audit(audit, "biometric.subject_created", command.Actor, subject, db.CurrentTenantId);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // A concurrent request created it first.
            throw new ConflictExceptionDomain("The biometric profile is being created; retry.", "subject_conflict");
        }
        return SubjectViewContracts.Of(subject);
    }
}
