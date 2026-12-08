using Microsoft.Extensions.Logging;
using Nexid.Auth;
using Nexid.Auth.Clients;
using Nexid.Bio.Contracts;
using Nexid.Common.Deployment;

namespace Nexid.Bio.Services;

/// <summary>Reads the organisation's biometric sign-in policy from the biometric service; any failure means "off".</summary>
public sealed class SignInPolicyService(IInternalJsonClientClientContracts client, DeployedModulesDeployment modules, ILogger<SignInPolicyService> logger)
{
    public async Task<SignInPolicyContracts> GetAsync(CancellationToken ct)
    {
        if (!modules.IsDeployed(ServiceNames.Biometric)) return SignInPolicyContracts.Off;
        try
        {
            return SignInPolicyContracts.Parse(await client.GetAsync(ServiceNames.Biometric, "internal/login-options", ct));
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !ct.IsCancellationRequested)
        {
            logger.LogWarning(ex, "The biometric sign-in policy is unavailable; biometric sign-in is refused");
            return SignInPolicyContracts.Off;
        }
    }
}
