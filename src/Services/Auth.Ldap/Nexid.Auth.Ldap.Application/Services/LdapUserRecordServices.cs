namespace Nexid.Auth.Ldap.Application.Services;

public sealed record LdapUserRecordServices(
    string Dn,
    string UniqueId,
    string Username,
    string? Email,
    string? DisplayName,
    string? GivenName,
    string? FamilyName,
    string? Department,
    string? JobTitle,
    IReadOnlyList<string> MemberOf,
    bool Disabled);
