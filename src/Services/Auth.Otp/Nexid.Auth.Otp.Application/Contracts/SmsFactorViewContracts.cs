namespace Nexid.Auth.Otp.Application.Contracts;

public sealed record SmsFactorViewContracts(bool Available, bool Enabled, string? Phone, IReadOnlyList<string> AllowedCountryCodes);
