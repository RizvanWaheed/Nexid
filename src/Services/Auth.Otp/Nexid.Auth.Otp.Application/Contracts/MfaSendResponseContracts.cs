namespace Nexid.Auth.Otp.Application.Contracts;

public sealed record MfaSendResponseContracts(Guid ChallengeId, string Destination, int ResendAfterSeconds);
