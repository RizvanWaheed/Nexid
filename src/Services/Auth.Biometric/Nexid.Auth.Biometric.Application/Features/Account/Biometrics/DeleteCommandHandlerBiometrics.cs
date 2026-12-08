using Nexid.Auth.Auditing;
using Nexid.Auth.Security;
using Nexid.Auth.Biometric.Application.Abstractions;
using Nexid.Auth.Biometric.Application.Services;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Biometric.Application.Features.Account.Biometrics;

/// <summary>Handles <see cref="DeleteCommandBiometrics"/>. Like removing any factor, it needs a second factor in this session.</summary>
public sealed class DeleteCommandHandlerBiometrics(ICurrentUserSecurity user, BiometricFactorService factors, IModalityClientAbstractions modalities,
    IAuditPublisherAuditing audit) : ICommandHandlerCqrs<DeleteCommandBiometrics, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(DeleteCommandBiometrics command, CancellationToken ct)
    {
        if (!LoginPolicyService.KnownModalities.Contains(command.Modality)) return OutcomeCqrs.NotFound();
        if (!user.HasMfa) return OutcomeCqrs.Problem(403, "step_up_required", "Verify with a second factor before removing it.");
        if (modalities.IsDeployed(command.Modality)) await modalities.EraseAsync(command.Modality, user.UserId, ct);
        await factors.RemovedAsync(user.TenantId!.Value, user.UserId, command.Modality, ct);
        await audit.RecordAsync(new AuditEntryAuditing("user.mfa.removed")
        {
            ActorType = "user", ActorId = user.UserId.ToString(), TargetType = "user", TargetId = user.UserId.ToString(),
            Data = new { method = "biometric", modality = command.Modality },
        }, ct);
        return OutcomeCqrs.NoContent();
    }
}
