namespace Nexid.Auth.Otp.Application.Contracts;

public sealed record LinkRedeemRequestContracts(string Token, string? FlowSecret);
