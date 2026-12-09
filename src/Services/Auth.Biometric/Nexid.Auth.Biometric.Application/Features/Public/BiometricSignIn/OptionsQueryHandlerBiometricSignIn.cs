using Nexid.Auth.Biometric.Application.Contracts;
using Nexid.Auth.Biometric.Application.Services;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Biometric.Application.Features.Public.BiometricSignIn;

/// <summary>Handles <see cref="OptionsQueryBiometricSignIn"/>.</summary>
public sealed class OptionsQueryHandlerBiometricSignIn(LoginPolicyService policies) : IQueryHandlerCqrs<OptionsQueryBiometricSignIn, BiometricLoginOptionsContracts>
{
    public async Task<BiometricLoginOptionsContracts> HandleAsync(OptionsQueryBiometricSignIn query, CancellationToken ct)
    {
        var (policy, _) = await policies.GetAsync(ct);
        var usable = policies.Usable(policy);
        var enabled = usable.Count > 0;
        return new BiometricLoginOptionsContracts(enabled, enabled && policy.AllowPrimary, enabled && policy.AllowMfa, enabled && policy.AllowIdentify,
            usable, enabled && policy.AllowIdentify ? policy.IdentifyModalities.Intersect(usable).ToList() : [], policy.RequireLiveness,
            policy.IdentifyMargin);
    }
}
