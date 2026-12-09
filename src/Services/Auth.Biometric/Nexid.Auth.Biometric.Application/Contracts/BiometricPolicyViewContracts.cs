using Nexid.Common.SharedKernel;
using Nexid.Auth.Biometric.Domain;

namespace Nexid.Auth.Biometric.Application.Contracts;

/// <summary>The tenant's biometric login policy (admin console), with the modalities this deployment runs.</summary>
[WireName("BiometricPolicy")]
public sealed record BiometricPolicyViewContracts(bool Enabled, IReadOnlyList<string> Modalities, bool AllowPrimary, bool AllowMfa, bool AllowIdentify,
    IReadOnlyList<string> IdentifyModalities, double IdentifyMargin, bool RequireLiveness, bool AllowSelfEnrollment, IReadOnlyList<string> DeployedModalities,
    DateTimeOffset? UpdatedAt)
{
    public static BiometricPolicyViewContracts Of(BiometricLoginPolicy p, IReadOnlyList<string> deployed, bool stored) =>
        new(p.Enabled, p.Modalities, p.AllowPrimary, p.AllowMfa, p.AllowIdentify, p.IdentifyModalities, p.IdentifyMargin, p.RequireLiveness, p.AllowSelfEnrollment,
            deployed, stored ? p.UpdatedAt : null);
}
