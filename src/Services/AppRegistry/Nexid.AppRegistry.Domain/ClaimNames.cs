namespace Nexid.AppRegistry.Domain;

/// <summary>Protocol-neutral claim names (OIDC spelling). SAML/WS-Fed map them to URIs on the way out.</summary>
public static class ClaimNames
{
    public const string Subject = "sub";
    public const string Name = "name";
    public const string PreferredUsername = "preferred_username";
    public const string GivenName = "given_name";
    public const string FamilyName = "family_name";
    public const string Locale = "locale";
    public const string Email = "email";
    public const string EmailVerified = "email_verified";
    public const string Role = "role";
    public const string Groups = "groups";
    public const string Tenant = "tenant";
    public const string TenantId = "tenant_id";

    private static readonly HashSet<string> Reserved = new(StringComparer.Ordinal)
    {
        Subject, "iss", "aud", "exp", "iat", "nbf", "nonce", "azp", "at_hash", "c_hash", "auth_time", "sid", "amr", "acr",
        Tenant, TenantId, "scope", "client_id", "jti", "cnf",
    };

    public static bool IsReserved(string type) => Reserved.Contains(type);

    /// <summary>User attributes that may be mapped into custom claims.</summary>
    public static readonly IReadOnlySet<string> UserAttributes = new HashSet<string>(StringComparer.Ordinal)
    {
        "userid", "username", "email", "displayname", "givenname", "familyname", "department", "jobtitle",
        "locale", "phonenumber", "externalid", "source", "tenantslug", "tenantname",
    };
}
