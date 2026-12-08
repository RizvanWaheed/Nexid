using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Auditing;
using Nexid.Auth.Security;
using Nexid.Auth.SharedKernel;
using Nexid.Auth.Biometric.Application.Abstractions;
using Nexid.Auth.Biometric.Application.Services;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Biometric.Application.Features.Account.Biometrics;

/// <summary>
/// Handles <see cref="EnrollCommandBiometrics"/>. A user who already has a biometric must have completed a second factor in
/// this session to add another, so a stolen password alone cannot plant an attacker's biometric.
/// The factor appears when the modality's enrollment event is consumed (a moment later).
/// </summary>
public sealed class EnrollCommandHandlerBiometrics(ICurrentUserSecurity user, LoginPolicyService policies, IBiometricAuthDbContextAbstractions db,
    IModalityClientAbstractions modalities, IAuditPublisherAuditing audit) : ICommandHandlerCqrs<EnrollCommandBiometrics, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(EnrollCommandBiometrics command, CancellationToken ct)
    {
        var (policy, _) = await policies.GetAsync(ct);
        if (!policy.AllowSelfEnrollment || !policies.Usable(policy).Contains(command.Modality))
            return OutcomeCqrs.Problem(403, "biometric_not_allowed", "You cannot enroll this biometric. Ask your administrator.");
        if (!user.HasMfa && await db.Factors.AnyAsync(f => f.UserId == user.UserId, ct))
            return OutcomeCqrs.Problem(403, "step_up_required", "Verify with a second factor before adding another biometric.");

        await modalities.EnsureUserSubjectAsync(user.UserId, ct);
        var result = await modalities.EnrollAsync(command.Modality, user.UserId, command.Capture, ct);
        if (!result.IsSuccess)
            return OutcomeCqrs.Problem(result.Status is >= 400 and < 500 ? result.Status : 502, result.ReasonCode ?? "enrollment_failed",
                result.Reason ?? "The biometric could not be enrolled.");
        await audit.RecordAsync(new AuditEntryAuditing("user.mfa.enrolled")
        {
            ActorType = "user", ActorId = user.UserId.ToString(), TargetType = "user", TargetId = user.UserId.ToString(),
            Data = new { method = "biometric", modality = command.Modality },
        }, ct);
        return OutcomeCqrs.Ok(result.Body);
    }
}
