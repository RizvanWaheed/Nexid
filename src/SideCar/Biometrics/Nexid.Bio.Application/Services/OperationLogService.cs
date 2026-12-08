using Nexid.Auth.Auditing;
using Nexid.Auth.SharedKernel;
using Nexid.Bio.Abstractions;
using Nexid.Bio.Domain;
using Nexid.Bio.Telemetry;

namespace Nexid.Bio.Services;

/// <summary>
/// Records an operation three ways: the modality's own operation log (lockout, reports), the Nexid audit trail
/// (hash chain, SIEM; committed with the same SaveChanges through the outbox) and metrics. No biometric data is logged.
/// </summary>
public sealed class OperationLogService(
    IBiometricDbContextAbstractions db,
    CurrentModalityService modality,
    IAuditPublisherAuditing audit,
    BiometricMetricsTelemetry metrics,
    TimeProvider time)
{
    public void Record(BiometricOperationKindDomain kind, string actor, Guid? subjectId = null, Guid? matchedSubjectId = null, MatchDecisionDomain? decision = null,
        double? score = null, double? threshold = null, double? quality = null, double? liveness = null, string? reasonCode = null, TimeSpan? elapsed = null, Guid? tenantId = null)
    {
        // In event handlers and system scopes the ambient tenant may be absent: callers pass it explicitly.
        var tenant = tenantId ?? db.CurrentTenantId;
        db.Operations.Add(new BiometricOperation
        {
            TenantId = tenant,
            Kind = kind,
            Modality = modality.Modality,
            SubjectId = subjectId,
            MatchedSubjectId = matchedSubjectId,
            Decision = decision,
            Score = score,
            Threshold = threshold,
            Quality = quality,
            Liveness = liveness,
            ReasonCode = BiometricOperation.Truncate(reasonCode, BiometricOperation.ReasonCodeMaxLength),
            Actor = BiometricOperation.Truncate(actor, BiometricOperation.ActorMaxLength),
            OccurredAt = time.GetUtcNow(),
        });

        var failed = decision is MatchDecisionDomain.Rejected or MatchDecisionDomain.NoMatch;
        audit.Enqueue(new AuditEntryAuditing($"biometric.{kind.ToString().ToLowerInvariant()}", failed ? AuditOutcomeDomain.Failure : AuditOutcomeDomain.Success)
        {
            TenantId = tenant,
            ActorType = actor.StartsWith("user:", StringComparison.Ordinal) ? "user" : actor.StartsWith("client:", StringComparison.Ordinal) ? "client" : "service",
            ActorId = actor.Contains(':') ? actor[(actor.IndexOf(':') + 1)..] : actor,
            TargetType = "biometric_subject",
            TargetId = (subjectId ?? matchedSubjectId)?.ToString(),
            Data = new { modality = modality.Route.Slug, decision = decision?.ToString(), score, threshold, quality, liveness, reasonCode },
        });

        metrics.Record(kind, modality.Modality, decision?.ToString() ?? reasonCode ?? "ok", elapsed ?? TimeSpan.Zero);
    }
}
