namespace Nexid.Auth.Otp.Application.Contracts;

/// <param name="Signature">Base64 ECDSA P-256/SHA-256 signature of <c>respond\n{challengeId}\n{deviceId}\n{approve|deny}\n{number}\n{timestamp}</c>.</param>
public sealed record DeviceRespondRequestContracts(Guid DeviceId, bool Approve, int? Number, long Timestamp, string Signature);
