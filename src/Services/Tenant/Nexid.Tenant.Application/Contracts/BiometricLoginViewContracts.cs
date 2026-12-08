using Nexid.Common.SharedKernel;

namespace Nexid.Tenant.Application.Contracts;

/// <summary>
/// Biometric sign-in offered on the login page: the modalities (slugs) usable as a first factor, whether a user can be
/// found by biometrics alone (<see cref="Identify"/>, with <see cref="IdentifyModalities"/>), and whether a login is needed (1:1).
/// </summary>
[WireName("BiometricLoginView")]
public sealed record BiometricLoginViewContracts(IReadOnlyList<string> Modalities, bool Verify, bool Identify, IReadOnlyList<string> IdentifyModalities);
