namespace Nexid.Auth.Passkey.Application.Contracts;

public sealed record PasskeyViewContracts(Guid Id, string Nickname, DateTimeOffset CreatedAt, DateTimeOffset? LastUsedAt, bool IsBackedUp, bool IsBackupEligible, IReadOnlyList<string> Transports);
