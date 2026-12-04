using Nexid.Auth.Contracts;

namespace Nexid.Auth.Ldap.Application.Services;

internal static class LdapUserRecordExtensionsServices
{
    public static DirectorySyncRecordContracts ToSyncRecord(this LdapUserRecordServices r) =>
        new(r.UniqueId, r.Username, r.Email, r.DisplayName, r.GivenName, r.FamilyName, r.Department, r.JobTitle, r.MemberOf, r.Disabled);
}
