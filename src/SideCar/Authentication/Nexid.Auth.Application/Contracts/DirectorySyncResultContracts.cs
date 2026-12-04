namespace Nexid.Auth.Contracts;

public sealed record DirectorySyncResultContracts(int Seen, int Created, int Updated, int Disabled, int Deprovisioned, int Skipped, IReadOnlyList<string> Warnings,
    IReadOnlyDictionary<string, Guid> UserIdsByUniqueId);
