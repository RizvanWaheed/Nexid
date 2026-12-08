using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Bio.Abstractions;
using Nexid.Bio.Contracts;
using Nexid.Bio.Domain;
using Nexid.Bio.Options;
using Nexid.Bio.Services;
using Nexid.Common.Cqrs;
using Nexid.Common.SharedKernel;

namespace Nexid.Bio.Features.Enrollments;

/// <summary>
/// Handles <see cref="CreateCommandEnrollments"/>: capture → quality/liveness → extraction → duplicate-identity check →
/// encrypt (bound to tenant, subject, modality, position, algorithm) → store, evicting the oldest beyond the retention limit.
/// </summary>
public sealed class CreateCommandHandlerEnrollments(
    CurrentModalityService context,
    IBiometricDbContextAbstractions db,
    SubjectDirectoryService subjects,
    CaptureProcessorService processor,
    ITemplateProtectorAbstractions protector,
    IGalleryCacheAbstractions gallery,
    OperationLogService operations,
    IEventPublisherMessaging events,
    IOptions<ModalityPolicyOptions> options,
    TimeProvider time,
    ILogger<CreateCommandHandlerEnrollments> logger) : ICommandHandlerCqrs<CreateCommandEnrollments, EnrollmentResultContracts>
{
    public async Task<EnrollmentResultContracts> HandleAsync(CreateCommandEnrollments command, CancellationToken ct)
    {
        var started = time.GetTimestamp();
        var capture = command.Capture;
        var tenantId = db.CurrentTenantId;
        var subject = await subjects.GetRequiredAsync(command.SubjectId, ct);
        if (!subject.IsActive)
            throw new ConflictExceptionDomain("Biometrics cannot be enrolled for a suspended subject.", ReasonCodesDomain.SubjectInactive);

        var outcome = await processor.ProcessAsync(capture, CapturePurposeContracts.Enrollment, ct);
        if (outcome.IsRejected)
        {
            operations.Record(BiometricOperationKindDomain.Enrollment, command.Actor, subject.SubjectId, decision: MatchDecisionDomain.Rejected,
                quality: outcome.Quality, liveness: outcome.Liveness?.Score, reasonCode: outcome.RejectionCode, elapsed: time.GetElapsedTime(started));
            await db.SaveChangesAsync(ct);
            throw new BiometricCaptureExceptionDomain(outcome.RejectionCode!, outcome.RejectionReason!);
        }

        var engine = processor.Engine;
        var raw = outcome.Template!;
        try
        {
            if (options.Value.PreventDuplicateEnrollment && await FindDuplicateScoreAsync(tenantId, subject.SubjectId, engine, raw, outcome.Threshold, ct) is double duplicate)
            {
                operations.Record(BiometricOperationKindDomain.Enrollment, command.Actor, subject.SubjectId, decision: MatchDecisionDomain.Rejected, score: duplicate,
                    threshold: outcome.Threshold, quality: outcome.Quality, liveness: outcome.Liveness?.Score, reasonCode: ReasonCodesDomain.DuplicateIdentity,
                    elapsed: time.GetElapsedTime(started));
                await db.SaveChangesAsync(ct);
                logger.LogWarning("Enrollment for subject {SubjectId} rejected: the sample matches another enrolled subject", subject.SubjectId);
                // Deliberately does not reveal which subject matched.
                throw new ConflictExceptionDomain("This biometric sample matches a different enrolled subject.", ReasonCodesDomain.DuplicateIdentity);
            }

            var wrapped = protector.Protect(raw, new TemplateBindingContracts(tenantId, subject.SubjectId, context.Modality, capture.Position, engine.Algorithm));
            var template = BiometricTemplate.Create(subject.SubjectId, context.Modality, capture.Position, capture.Source, engine.Algorithm,
                wrapped.Data, wrapped.KeyId, outcome.Quality, time.GetUtcNow());
            var existing = await db.Templates.Where(t => t.SubjectId == subject.SubjectId).ToListAsync(ct);
            var evicted = TemplateRetention.SelectEvictions(existing, capture.Position, options.Value.MaxTemplatesPerPosition);
            db.Templates.RemoveRange(evicted);
            db.Templates.Add(template);
            operations.Record(BiometricOperationKindDomain.Enrollment, command.Actor, subject.SubjectId, quality: outcome.Quality,
                liveness: outcome.Liveness?.Score, elapsed: time.GetElapsedTime(started));
            events.Enqueue(new BiometricEnrolledEvents(subject.SubjectId, subject.UserId, context.Route.Slug, template.Id) { TenantId = tenantId });
            await db.SaveChangesAsync(ct);
            gallery.Invalidate(tenantId);
            logger.LogInformation("Enrolled {Position} template {TemplateId} for subject {SubjectId} (quality {Quality:F1})",
                capture.Position, template.Id, subject.SubjectId, outcome.Quality);
            return new EnrollmentResultContracts(template.Id, context.Modality, capture.Position, engine.Algorithm, outcome.Quality,
                outcome.Liveness?.Score, evicted.Select(t => t.Id).ToArray());
        }
        finally
        {
            CryptographicOperations.ZeroMemory(raw);
        }
    }

    private async Task<double?> FindDuplicateScoreAsync(Guid tenantId, Guid subjectId, IBiometricEngineAbstractions engine, byte[] raw, double threshold, CancellationToken ct)
    {
        var entries = await gallery.GetAsync(tenantId, ct);
        if (entries.Count == 0) return null;
        var probe = engine.CreateProbe(raw);
        foreach (var entry in entries)
        {
            if (entry.SubjectId == subjectId) continue;
            var score = probe.Score(entry.Template);
            if (score >= threshold) return Math.Round(score, 4);
        }
        return null;
    }
}
