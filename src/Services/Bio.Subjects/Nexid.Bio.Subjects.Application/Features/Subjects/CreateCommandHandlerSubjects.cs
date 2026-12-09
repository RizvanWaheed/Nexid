using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Auditing;
using Nexid.Auth.Clients;
using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Auth.SharedKernel;
using Nexid.Bio.Subjects.Application.Abstractions;
using Nexid.Bio.Subjects.Application.Contracts;
using Nexid.Bio.Subjects.Application.Services;
using Nexid.Bio.Subjects.Domain;
using Nexid.Common.Cqrs;
using Nexid.Common.SharedKernel;

namespace Nexid.Bio.Subjects.Application.Features.Subjects;

/// <summary>Handles <see cref="CreateCommandSubjects"/>.</summary>
public sealed class CreateCommandHandlerSubjects(ISubjectsDbContextAbstractions db, IDirectoryClientClientContracts directory, IEventPublisherMessaging events,
    IAuditPublisherAuditing audit, TimeProvider time) : ICommandHandlerCqrs<CreateCommandSubjects, SubjectViewContracts>
{
    public async Task<SubjectViewContracts> HandleAsync(CreateCommandSubjects command, CancellationToken ct)
    {
        var input = command.Input;
        var now = time.GetUtcNow();
        BiometricSubject subject;
        if (input.UserId is Guid userId)
        {
            if (!command.AllowUserLink) throw new ForbiddenExceptionDomain("Only administrators can link a subject to a user.");
            _ = await directory.GetUserAsync(userId, ct) ?? throw new NotFoundExceptionDomain("User");
            if (await db.Subjects.AnyAsync(s => s.Id == userId || s.UserId == userId, ct))
                throw new ConflictExceptionDomain("This user already has a biometric subject.", "subject_exists");
            subject = BiometricSubject.Create(userId, input.ExternalId, input.DisplayName, userId, now);
        }
        else
        {
            subject = BiometricSubject.Create(Guid.CreateVersion7(now), input.ExternalId, input.DisplayName, null, now);
        }
        if (await db.Subjects.AnyAsync(s => s.ExternalId == subject.ExternalId, ct))
            throw new ConflictExceptionDomain($"A subject with external id '{subject.ExternalId}' already exists.", "subject_exists");
        db.Subjects.Add(subject);
        SubjectEventsService.Registered(events, subject, db.CurrentTenantId);
        SubjectEventsService.Audit(audit, "biometric.subject_created", command.Actor, subject, db.CurrentTenantId);
        await db.SaveChangesAsync(ct);
        return SubjectViewContracts.Of(subject);
    }
}
