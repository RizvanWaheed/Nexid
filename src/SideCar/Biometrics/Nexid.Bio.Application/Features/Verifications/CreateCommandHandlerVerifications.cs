using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Nexid.Bio.Abstractions;
using Nexid.Bio.Contracts;
using Nexid.Bio.Domain;
using Nexid.Bio.Options;
using Nexid.Bio.Services;
using Nexid.Common.Cqrs;

namespace Nexid.Bio.Features.Verifications;

/// <summary>
/// Handles <see cref="CreateCommandVerifications"/>. Repeated failures (no match or failed liveness) within the lockout
/// window block the subject in this modality.
/// </summary>
public sealed class CreateCommandHandlerVerifications(
    CurrentModalityService context,
    IBiometricDbContextAbstractions db,
    SubjectDirectoryService subjects,
    CaptureProcessorService processor,
    ITemplateProtectorAbstractions protector,
    OperationLogService operations,
    IOptions<ModalityPolicyOptions> options,
    TimeProvider time,
    ILogger<CreateCommandHandlerVerifications> logger) : ICommandHandlerCqrs<CreateCommandVerifications, VerificationResultContracts>
{
    public async Task<VerificationResultContracts> HandleAsync(CreateCommandVerifications command, CancellationToken ct)
    {
        var started = time.GetTimestamp();
        var capture = command.Capture;
        var policy = options.Value;
        var subject = await subjects.GetRequiredAsync(command.SubjectId, ct);
        var enrolled = await db.Templates
            .Where(t => t.SubjectId == subject.SubjectId && (capture.Position == BiometricPositionDomain.Unspecified || t.Position == capture.Position))
            .ToListAsync(ct);
        if (enrolled.Count == 0)
            throw new BiometricRequestExceptionDomain(ReasonCodesDomain.NotEnrolled,
                $"The subject has no enrolled {context.Modality} template{(capture.Position == BiometricPositionDomain.Unspecified ? string.Empty : $" for {capture.Position}")}.");

        if (!subject.IsActive)
            return await FinishAsync(command, MatchDecisionDomain.Rejected, null, processor.Threshold, 0, null, ReasonCodesDomain.SubjectInactive, "The subject is suspended.", started, ct);

        var since = time.GetUtcNow() - policy.LockoutWindow;
        var failures = await db.Operations.CountAsync(o => o.SubjectId == subject.SubjectId && o.Kind == BiometricOperationKindDomain.Verification && o.OccurredAt >= since
            && (o.Decision == MatchDecisionDomain.NoMatch || o.ReasonCode == ReasonCodesDomain.LivenessFailed), ct);
        if (failures >= policy.MaxFailedVerifications)
        {
            logger.LogWarning("Verification for subject {SubjectId} blocked: {Failures} recent failures", subject.SubjectId, failures);
            return await FinishAsync(command, MatchDecisionDomain.Rejected, null, processor.Threshold, 0, null, ReasonCodesDomain.SubjectLockedOut,
                $"Too many failed attempts. Try again after {policy.LockoutWindow.TotalMinutes:F0} minutes.", started, ct);
        }

        var outcome = await processor.ProcessAsync(capture, CapturePurposeContracts.Verification, ct);
        if (outcome.IsRejected)
            return await FinishAsync(command, MatchDecisionDomain.Rejected, null, outcome.Threshold, outcome.Quality, outcome.Liveness?.Score,
                outcome.RejectionCode, outcome.RejectionReason, started, ct);

        var engine = processor.Engine;
        var comparable = enrolled.Where(t => t.Algorithm == engine.Algorithm).ToList();
        if (comparable.Count == 0)
            throw new BiometricRequestExceptionDomain(ReasonCodesDomain.ReenrollmentRequired,
                $"The enrolled templates use a retired algorithm; the subject must re-enroll with '{engine.Algorithm}'.");

        var probeTemplate = outcome.Template!;
        double best = double.NegativeInfinity;
        try
        {
            var probe = engine.CreateProbe(probeTemplate);
            foreach (var template in comparable)
            {
                var raw = protector.Unprotect(template.ProtectedData,
                    new TemplateBindingContracts(template.TenantId, template.SubjectId, template.Modality, template.Position, template.Algorithm));
                try
                {
                    best = Math.Max(best, probe.Score(engine.Prepare(raw)));
                }
                finally
                {
                    CryptographicOperations.ZeroMemory(raw);
                }
            }
        }
        finally
        {
            CryptographicOperations.ZeroMemory(probeTemplate);
        }

        var score = Math.Round(best, 4);
        var decision = score >= outcome.Threshold ? MatchDecisionDomain.Match : MatchDecisionDomain.NoMatch;
        return await FinishAsync(command, decision, score, outcome.Threshold, outcome.Quality, outcome.Liveness?.Score, null,
            decision == MatchDecisionDomain.Match ? null : "The biometric sample does not match the enrolled templates.", started, ct);
    }

    private async Task<VerificationResultContracts> FinishAsync(CreateCommandVerifications command, MatchDecisionDomain decision, double? score, double threshold, double quality,
        double? liveness, string? reasonCode, string? reason, long started, CancellationToken ct)
    {
        operations.Record(BiometricOperationKindDomain.Verification, command.Actor, command.SubjectId, decision == MatchDecisionDomain.Match ? command.SubjectId : null,
            decision, score, threshold, quality, liveness, reasonCode, time.GetElapsedTime(started));
        await db.SaveChangesAsync(ct);
        return new VerificationResultContracts(decision, context.Modality, score, threshold, quality, liveness, reasonCode, reason);
    }
}
