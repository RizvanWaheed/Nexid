namespace Nexid.Auth.Otp.Application.Contracts;

public sealed record PushStatusRequestContracts(string PendingToken, Guid ChallengeId);
