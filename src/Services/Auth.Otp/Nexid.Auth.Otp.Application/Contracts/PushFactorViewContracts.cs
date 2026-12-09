namespace Nexid.Auth.Otp.Application.Contracts;

public sealed record PushFactorViewContracts(bool Available, IReadOnlyList<PushDeviceViewContracts> Devices);
