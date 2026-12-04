namespace Nexid.Auth.Totp.Application.Contracts;

public sealed record RecoveryCodesResponseContracts(IReadOnlyList<string> RecoveryCodes);
