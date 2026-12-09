namespace Nexid.Auth.Otp.Application.Contracts;

public sealed record SmsConfirmRequestContracts(Guid ChallengeId, string Code);
