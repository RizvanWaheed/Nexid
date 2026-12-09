namespace Nexid.Auth.Otp.Application.Contracts;

/// <param name="Number">Shown in the browser; the user picks it on the phone (null without number matching).</param>
public sealed record PushStartResponseContracts(Guid ChallengeId, int? Number, DateTimeOffset ExpiresAt, int Devices);
