namespace Nexid.Auth.Otp.Application.Contracts;

/// <param name="PublicKey">SubjectPublicKeyInfo (DER, base64) of a P-256 key generated on the phone.</param>
public sealed record DeviceActivateRequestContracts(string Code, string PublicKey, string Name, string Platform, string? PushToken);
