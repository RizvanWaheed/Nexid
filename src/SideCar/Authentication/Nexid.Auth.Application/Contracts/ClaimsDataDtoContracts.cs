namespace Nexid.Auth.Contracts;

/// <summary>Everything the OIDC service needs to build tokens for a user and application.</summary>
public sealed record ClaimsDataDtoContracts(UserDtoContracts User, IReadOnlyList<Guid> GroupIds, IReadOnlyList<string> GroupNames, IReadOnlyList<string> Roles);
