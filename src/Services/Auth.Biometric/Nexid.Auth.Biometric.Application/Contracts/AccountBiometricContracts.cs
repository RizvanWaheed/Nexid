using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Biometric.Application.Contracts;

/// <summary>One modality on the account page: whether the user enrolled it and whether it can be used.</summary>
[WireName("AccountBiometric")]
public sealed record AccountBiometricContracts(string Modality, bool Available, bool Enrolled, DateTimeOffset? EnrolledAt, DateTimeOffset? LastUsedAt, int Templates);
