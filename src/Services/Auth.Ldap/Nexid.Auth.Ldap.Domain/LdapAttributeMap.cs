namespace Nexid.Auth.Ldap.Domain;

public sealed class LdapAttributeMap
{
    public string UniqueId { get; set; } = "objectGUID";
    public string Username { get; set; } = "sAMAccountName";
    public string Email { get; set; } = "mail";
    public string DisplayName { get; set; } = "displayName";
    public string GivenName { get; set; } = "givenName";
    public string FamilyName { get; set; } = "sn";
    public string Department { get; set; } = "department";
    public string JobTitle { get; set; } = "title";
    public string MemberOf { get; set; } = "memberOf";
}
