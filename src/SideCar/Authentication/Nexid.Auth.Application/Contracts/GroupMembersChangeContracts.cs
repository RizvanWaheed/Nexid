namespace Nexid.Auth.Contracts;

public sealed record GroupMembersChangeContracts(IReadOnlyList<Guid> Add, IReadOnlyList<Guid> Remove);
