namespace Nexid.Auth.Otp.Application.Contracts;

public sealed record EmailVerifyRequestContracts(Guid FlowId, string Code);
