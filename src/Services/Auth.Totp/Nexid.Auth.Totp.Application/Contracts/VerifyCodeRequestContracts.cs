namespace Nexid.Auth.Totp.Application.Contracts;

public sealed record VerifyCodeRequestContracts(string PendingToken, string Code);
