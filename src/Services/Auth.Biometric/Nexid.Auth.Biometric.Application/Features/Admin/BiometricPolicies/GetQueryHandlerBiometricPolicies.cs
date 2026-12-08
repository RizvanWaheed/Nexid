using Nexid.Auth.Biometric.Application.Contracts;
using Nexid.Auth.Biometric.Application.Services;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Biometric.Application.Features.Admin.BiometricPolicies;

/// <summary>Handles <see cref="GetQueryBiometricPolicies"/>.</summary>
public sealed class GetQueryHandlerBiometricPolicies(LoginPolicyService policies) : IQueryHandlerCqrs<GetQueryBiometricPolicies, BiometricPolicyViewContracts>
{
    public async Task<BiometricPolicyViewContracts> HandleAsync(GetQueryBiometricPolicies query, CancellationToken ct)
    {
        var (policy, stored) = await policies.GetAsync(ct);
        return BiometricPolicyViewContracts.Of(policy, policies.Deployed(), stored);
    }
}
