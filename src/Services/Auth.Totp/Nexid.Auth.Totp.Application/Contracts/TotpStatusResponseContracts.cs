namespace Nexid.Auth.Totp.Application.Contracts;

public sealed record TotpStatusResponseContracts(bool Enabled, int RecoveryCodesLeft);
