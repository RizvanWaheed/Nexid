namespace Nexid.Auth.Totp.Application.Contracts;

public sealed record TotpSetupResponseContracts(string SharedKey, string OtpauthUri);
