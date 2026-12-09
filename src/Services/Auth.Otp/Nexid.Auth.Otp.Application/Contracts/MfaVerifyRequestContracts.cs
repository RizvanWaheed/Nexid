namespace Nexid.Auth.Otp.Application.Contracts;

public sealed record MfaVerifyRequestContracts(string PendingToken, Guid ChallengeId, string Code);
