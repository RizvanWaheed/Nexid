namespace Nexid.Protocol.LdapServer.Domain.Filters;

/// <summary>
/// extensibleMatch. Supported: no rule / caseIgnoreMatch (2.5.13.2) / caseExactMatch (2.5.13.5) / distinguishedNameMatch (2.5.13.1),
/// and Active Directory's LDAP_MATCHING_RULE_IN_CHAIN (1.2.840.113556.1.4.1941), evaluated as plain equality because the
/// virtual directory has no nested groups. Anything else is undefined.
/// </summary>
public sealed record ExtensibleFilter(string? MatchingRule, string? Attribute, string Value, bool DnAttributes) : LdapFilter
{
    public override bool? Matches(DirectoryEntry entry)
    {
        if (Attribute is null) return null;
        bool? attributeMatch = MatchingRule switch
        {
            null or "2.5.13.2" or "caseIgnoreMatch" or "2.5.13.1" or "distinguishedNameMatch" or "1.2.840.113556.1.4.1941" =>
                entry.Get(Attribute).Any(v => DirectoryEntry.ValueEquals(Attribute, v, Value)),
            "2.5.13.5" or "caseExactMatch" => entry.Get(Attribute).Any(v => string.Equals(v, Value, StringComparison.Ordinal)),
            _ => null,
        };
        if (attributeMatch != false || !DnAttributes) return attributeMatch;
        return entry.Dn.Rdns.Any(r => string.Equals(DirectoryEntry.Canonical(r.Type), DirectoryEntry.Canonical(Attribute), StringComparison.OrdinalIgnoreCase)
                                      && string.Equals(r.Value, Value, StringComparison.OrdinalIgnoreCase));
    }
}
