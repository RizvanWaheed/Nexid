namespace Nexid.Auth.Otp.Application.Contracts;

/// <param name="Available">The organisation allows e-mail codes and the installation can send e-mail.</param>
public sealed record EmailFactorViewContracts(bool Available, bool Enabled, string? Address, bool AddressConfirmed);
