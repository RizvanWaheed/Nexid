namespace Nexid.Protocol.Saml.Domain;

/// <summary>Attribute names an upstream IdP uses for profile data; each entry lists alternatives, first match wins.</summary>
public sealed class SamlAttributeMap
{
    public List<string> Email { get; set; } = [];
    public List<string> GivenName { get; set; } = [];
    public List<string> FamilyName { get; set; } = [];
    public List<string> DisplayName { get; set; } = [];

    public static SamlAttributeMap CreateDefault() => new()
    {
        Email = ["email", "mail", "urn:oid:0.9.2342.19200300.100.1.3", "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/emailaddress"],
        GivenName = ["given_name", "givenName", "urn:oid:2.5.4.42", "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/givenname"],
        FamilyName = ["family_name", "sn", "urn:oid:2.5.4.4", "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/surname"],
        DisplayName = ["name", "displayName", "urn:oid:2.16.840.1.113730.3.1.241", "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name"],
    };

    public static string? First(IReadOnlyDictionary<string, IReadOnlyList<string>> attributes, IReadOnlyList<string> candidates) =>
        candidates.Select(c => attributes.TryGetValue(c, out var v) ? v.FirstOrDefault(x => !string.IsNullOrWhiteSpace(x)) : null)
            .FirstOrDefault(v => v is not null)?.Trim();
}
