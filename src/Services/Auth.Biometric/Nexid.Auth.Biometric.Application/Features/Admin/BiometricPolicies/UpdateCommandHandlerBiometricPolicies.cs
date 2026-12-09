using Nexid.Auth.Auditing;
using Nexid.Auth.Security;
using Nexid.Auth.Biometric.Application.Abstractions;
using Nexid.Auth.Biometric.Application.Contracts;
using Nexid.Auth.Biometric.Application.Services;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Biometric.Application.Features.Admin.BiometricPolicies;

/// <summary>Handles <see cref="UpdateCommandBiometricPolicies"/>.</summary>
public sealed class UpdateCommandHandlerBiometricPolicies(IBiometricAuthDbContextAbstractions db, LoginPolicyService policies, ICurrentUserSecurity user,
    IAuditPublisherAuditing audit, TimeProvider time) : ICommandHandlerCqrs<UpdateCommandBiometricPolicies, BiometricPolicyViewContracts>
{
    public async Task<BiometricPolicyViewContracts> HandleAsync(UpdateCommandBiometricPolicies command, CancellationToken ct)
    {
        var input = command.Input;
        var (policy, stored) = await policies.GetAsync(ct);
        policy.Enabled = input.Enabled;
        policy.Modalities = [.. input.Modalities ?? []];
        policy.AllowPrimary = input.AllowPrimary;
        policy.AllowMfa = input.AllowMfa;
        policy.AllowIdentify = input.AllowIdentify;
        policy.IdentifyModalities = [.. input.IdentifyModalities ?? []];
        policy.IdentifyMargin = input.IdentifyMargin;
        policy.RequireLiveness = input.RequireLiveness;
        policy.AllowSelfEnrollment = input.AllowSelfEnrollment;
        policy.Validate(LoginPolicyService.KnownModalities.ToHashSet(StringComparer.Ordinal));
        policy.UpdatedAt = time.GetUtcNow();
        if (!stored) db.Policies.Add(policy);
        audit.Enqueue(new AuditEntryAuditing("tenant.biometric_policy.updated")
        {
            ActorType = "user", ActorId = user.UserId.ToString(), TargetType = "tenant", TargetId = db.CurrentTenantId.ToString(),
            Data = new { policy.Enabled, policy.Modalities, policy.AllowPrimary, policy.AllowMfa, policy.AllowIdentify, policy.IdentifyModalities,
                policy.IdentifyMargin, policy.RequireLiveness, policy.AllowSelfEnrollment },
        });
        await db.SaveChangesAsync(ct);
        return BiometricPolicyViewContracts.Of(policy, policies.Deployed(), stored: true);
    }
}
