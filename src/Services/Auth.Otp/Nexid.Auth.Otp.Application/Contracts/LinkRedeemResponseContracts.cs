namespace Nexid.Auth.Otp.Application.Contracts;

public sealed record LinkRedeemResponseContracts(string Assertion, string? ReturnUrl);
