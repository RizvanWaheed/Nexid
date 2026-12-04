namespace Nexid.Auth.Contracts;

/// <summary>One identity read from an external directory (LDAP/AD).</summary>
public sealed record DirectorySyncRecordContracts(
    string UniqueId,
    string Username,
    string? Email,
    string? DisplayName,
    string? GivenName,
    string? FamilyName,
    string? Department,
    string? JobTitle,
    IReadOnlyList<string> GroupDns,
    bool Disabled);
