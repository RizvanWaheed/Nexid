using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Biometric.Application.Contracts;

[WireName("BiometricPolicyInput")]
public sealed record BiometricPolicyInputContracts(bool Enabled, IReadOnlyList<string> Modalities, bool AllowPrimary, bool AllowMfa, bool AllowIdentify,
    IReadOnlyList<string> IdentifyModalities, double IdentifyMargin, bool RequireLiveness, bool AllowSelfEnrollment);
