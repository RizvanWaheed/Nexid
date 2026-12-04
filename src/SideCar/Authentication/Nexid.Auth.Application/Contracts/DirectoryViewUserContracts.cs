namespace Nexid.Auth.Contracts;

/// <summary>An active user as projected to directory-style protocols (LDAP server, SCIM reads). Roles are for the requested application.</summary>
public sealed record DirectoryViewUserContracts(Guid Id, string UserName, string? Email, string DisplayName, string? GivenName, string? FamilyName, string? Department,
    string? JobTitle, string? PhoneNumber, string? Locale, string? ExternalId, IReadOnlyList<Guid> GroupIds, IReadOnlyList<string> Roles);
