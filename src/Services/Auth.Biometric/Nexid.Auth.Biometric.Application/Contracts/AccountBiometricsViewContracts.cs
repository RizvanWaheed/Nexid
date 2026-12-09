using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Biometric.Application.Contracts;

[WireName("AccountBiometrics")]
public sealed record AccountBiometricsViewContracts(bool Enabled, bool SelfEnrollment, bool UsableForSignIn, bool UsableForMfa, IReadOnlyList<AccountBiometricContracts> Modalities);
