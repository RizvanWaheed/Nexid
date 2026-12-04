namespace Nexid.Auth.Passkey.Application.Contracts;

public sealed record RegisterPasskeyResponseContracts(Guid Id, string Nickname, DateTimeOffset CreatedAt, string? Assertion);
