using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Biometric.Application.Contracts;

/// <summary>
/// Biometric sign-in offered on the login page (<c>/api/auth/biometric/options</c>) and enforced by each modality service's
/// own sign-in endpoints, which read it from <c>/internal/login-options</c>.
/// </summary>
[WireName("BiometricLoginOptions")]
public sealed record BiometricLoginOptionsContracts(bool Enabled, bool Verify, bool Mfa, bool Identify, IReadOnlyList<string> Modalities, IReadOnlyList<string> IdentifyModalities,
    bool RequireLiveness, double IdentifyMargin);
