using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Auditing;
using Nexid.Auth.Messaging.Events;
using Nexid.Auth.Messaging;
using Nexid.Auth.SharedKernel;
using Nexid.Bio.Abstractions;
using Nexid.Bio.Contracts;
using Nexid.Bio.Domain;
using Nexid.Common.Cqrs;

namespace Nexid.Bio.Services;

/// <summary>
/// What the three sign-in flows share: the user's enrolled subject in this modality, the liveness rule, the uniform
/// first-factor failure (no hint of who is enrolled; the reason goes to the audit trail) and the "last used" event.
/// </summary>
public sealed class SignInSupportService(IBiometricDbContextAbstractions db, CurrentModalityService modality, IEnumerable<ILivenessDetectorAbstractions> liveness,
    IAuditPublisherAuditing audit, IEventPublisherMessaging events)
{
    public const string FailureCode = "invalid_biometric";
    public const string FailureTitle = "We couldn't verify you. Make sure your face or finger is well lit and fully in view, then try again.";

    /// <summary>The user's subject here (its id is the user id) if it is active and has a template of the current algorithm family.</summary>
    public async Task<Guid?> EnrolledSubjectAsync(Guid userId, CancellationToken ct)
    {
        var subject = await db.SubjectReplicas.AsNoTracking()
            .Where(s => s.UserId == userId && !s.IsDeleted).Select(s => (Guid?)s.SubjectId).FirstOrDefaultAsync(ct);
        return subject is Guid id && await db.Templates.AnyAsync(t => t.SubjectId == id, ct) ? id : null;
    }

    /// <summary>True when the policy wants liveness, this modality has a detector and the capture carried no score.</summary>
    public bool LivenessMissing(SignInPolicyContracts policy, double? score) =>
        policy.RequireLiveness && score is null && liveness.Any(d => d.Supports(modality.Modality));

    public async Task<OutcomeCqrs> FirstFactorFailureAsync(string flow, string reason, Guid? userId, CancellationToken ct)
    {
        await audit.RecordAsync(new AuditEntryAuditing("user.login.failed", AuditOutcomeDomain.Failure)
        {
            TenantId = db.CurrentTenantId,
            ActorType = userId is null ? "anonymous" : "user",
            ActorId = userId?.ToString(),
            TargetType = userId is null ? null : "user",
            TargetId = userId?.ToString(),
            Data = new { method = "biometric", flow, modality = modality.Route.Slug, reason },
        }, ct);
        return OutcomeCqrs.Problem(401, FailureCode, FailureTitle);
    }

    public async Task<OutcomeCqrs> SecondFactorFailureAsync(Guid userId, string reason, CancellationToken ct)
    {
        await audit.RecordAsync(new AuditEntryAuditing("user.mfa.failed", AuditOutcomeDomain.Failure)
        {
            TenantId = db.CurrentTenantId, ActorType = "user", ActorId = userId.ToString(), TargetType = "user", TargetId = userId.ToString(),
            Data = new { method = "biometric", modality = modality.Route.Slug, reason },
        }, ct);
        return reason == ReasonCodesDomain.SubjectLockedOut
            ? OutcomeCqrs.Problem(429, "biometric_locked", "Too many failed attempts. Try another method.")
            : OutcomeCqrs.Problem(400, FailureCode, "The biometric did not match. Try again or use another method.");
    }

    /// <summary>Lets the sign-in service record when the factor was last used.</summary>
    public Task SignedInAsync(Guid userId, CancellationToken ct)
    {
        events.Enqueue(new BiometricSignedInEvents(userId, modality.Route.Slug) { TenantId = db.CurrentTenantId });
        return db.SaveChangesAsync(ct);
    }
}
