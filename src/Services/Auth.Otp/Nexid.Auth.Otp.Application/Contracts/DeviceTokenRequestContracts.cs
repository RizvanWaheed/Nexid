namespace Nexid.Auth.Otp.Application.Contracts;

/// <param name="Signature">Signature of <c>token\n{deviceId}\n{pushToken}\n{timestamp}</c>.</param>
public sealed record DeviceTokenRequestContracts(string? PushToken, long Timestamp, string Signature);
