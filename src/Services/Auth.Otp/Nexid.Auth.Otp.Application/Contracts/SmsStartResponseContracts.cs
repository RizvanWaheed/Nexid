namespace Nexid.Auth.Otp.Application.Contracts;

public sealed record SmsStartResponseContracts(Guid ChallengeId, string Phone, int ResendAfterSeconds);
