using Nexid.Common.SharedKernel;

namespace Nexid.Auth.SharedKernel;

/// <summary>
/// URI names of the standard claims for assertion protocols: OASIS/LDAP OIDs (SAML 2.0 "uri" attribute profile, eduPerson,
/// most SaaS) and the WS-* / Microsoft claim URIs (WS-Federation, ADFS-style SAML service providers).
/// </summary>
[WireName("ClaimTypeUris")]
public static class ClaimTypeUrisDomain
{
    public sealed record Names(string Oid, string? OidFriendlyName, string Microsoft);

    private static readonly Dictionary<string, Names> Map = new(StringComparer.Ordinal)
    {
        ["sub"] = new("urn:oid:0.9.2342.19200300.100.1.1", "uid", "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier"),
        ["email"] = new("urn:oid:0.9.2342.19200300.100.1.3", "mail", "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/emailaddress"),
        ["name"] = new("urn:oid:2.16.840.1.113730.3.1.241", "displayName", "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name"),
        ["given_name"] = new("urn:oid:2.5.4.42", "givenName", "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/givenname"),
        ["family_name"] = new("urn:oid:2.5.4.4", "sn", "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/surname"),
        ["preferred_username"] = new("urn:oid:1.3.6.1.4.1.5923.1.1.1.6", "eduPersonPrincipalName", "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/upn"),
        ["locale"] = new("urn:oid:2.16.840.1.113730.3.1.39", "preferredLanguage", "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/locality"),
        ["role"] = new("urn:oid:1.3.6.1.4.1.5923.1.1.1.7", "eduPersonEntitlement", "http://schemas.microsoft.com/ws/2008/06/identity/claims/role"),
        ["groups"] = new("urn:oid:1.3.6.1.4.1.5923.1.5.1.1", "isMemberOf", "http://schemas.xmlsoap.org/claims/Group"),
    };

    public static Names? For(string claimType) => Map.GetValueOrDefault(claimType);

    /// <summary>Claims that are protocol plumbing rather than user attributes.</summary>
    public static bool IsInternal(string claimType) => claimType is "email_verified" or "tenant_id";
}
