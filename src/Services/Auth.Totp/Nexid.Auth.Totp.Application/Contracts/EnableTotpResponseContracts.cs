namespace Nexid.Auth.Totp.Application.Contracts;

public sealed record EnableTotpResponseContracts(IReadOnlyList<string> RecoveryCodes, string? Assertion);
