using Microsoft.EntityFrameworkCore;
using Nexid.Auth;
using Nexid.Auth.Biometric.Application.Abstractions;
using Nexid.Auth.Biometric.Domain;

namespace Nexid.Auth.Biometric.Application.Services;

/// <summary>Reads the tenant policy (defaults when none is stored) and the modalities this deployment runs.</summary>
public sealed class LoginPolicyService(IBiometricAuthDbContextAbstractions db, IModalityClientAbstractions modalities)
{
    /// <summary>Slugs of every modality service, in display order.</summary>
    public static readonly IReadOnlyList<string> KnownModalities =
        ServiceNames.BioModalities.Select(s => s["bio-".Length..]).ToList();

    public async Task<(BiometricLoginPolicy Policy, bool Stored)> GetAsync(CancellationToken ct)
    {
        var stored = await db.Policies.FirstOrDefaultAsync(ct);
        return (stored ?? BiometricLoginPolicy.Default(db.CurrentTenantId), stored is not null);
    }

    public IReadOnlyList<string> Deployed() => KnownModalities.Where(modalities.IsDeployed).ToList();

    /// <summary>The policy's modalities that are also deployed.</summary>
    public IReadOnlyList<string> Usable(BiometricLoginPolicy policy) =>
        policy.Enabled ? policy.Modalities.Where(m => KnownModalities.Contains(m) && modalities.IsDeployed(m)).ToList() : [];

    /// <summary>The amr values of a modality: always <c>bio</c>, plus the RFC 8176 value where one exists.</summary>
    public static IReadOnlyList<string> AmrOf(string modality) => modality switch
    {
        "face" => ["bio", "face"],
        "fingerprint" => ["bio", "fpt"],
        "iris" => ["bio", "iris"],
        "retina" => ["bio", "retina"],
        _ => ["bio"],
    };
}
