namespace Nexid.Protocol.LdapServer.Domain;

/// <summary>An entry of the virtual directory. Attribute names are canonicalised (aliases such as commonName → cn).</summary>
public sealed class DirectoryEntry(DistinguishedName dn)
{
    private static readonly Dictionary<string, string> Aliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["commonName"] = "cn", ["surname"] = "sn", ["userid"] = "uid", ["gn"] = "givenName", ["organizationName"] = "o",
        ["organizationalUnitName"] = "ou", ["domainComponent"] = "dc", ["rfc822Mailbox"] = "mail", ["email"] = "mail",
    };

    private static readonly HashSet<string> DnValued = new(StringComparer.OrdinalIgnoreCase) { "member", "memberOf", "uniqueMember", "entryDN" };
    private static readonly HashSet<string> Operational = new(StringComparer.OrdinalIgnoreCase)
        { "entryUUID", "entryDN", "structuralObjectClass", "hasSubordinates", "subschemaSubentry", "createTimestamp", "modifyTimestamp" };

    private readonly Dictionary<string, List<string>> _attributes = new(StringComparer.OrdinalIgnoreCase);

    public DistinguishedName Dn { get; } = dn;
    public IReadOnlyDictionary<string, List<string>> Attributes => _attributes;

    public static string Canonical(string name) => Aliases.GetValueOrDefault(name, name);
    public static bool IsDnValued(string name) => DnValued.Contains(Canonical(name));
    public static bool IsOperational(string name) => Operational.Contains(Canonical(name));

    public DirectoryEntry Add(string name, IEnumerable<string?> values)
    {
        var list = values.Where(v => !string.IsNullOrEmpty(v)).Select(v => v!).ToList();
        if (list.Count == 0) return this;
        var key = Canonical(name);
        if (_attributes.TryGetValue(key, out var existing)) existing.AddRange(list);
        else _attributes[key] = list;
        return this;
    }

    public DirectoryEntry Add(string name, string? value) => Add(name, [value]);

    public IReadOnlyList<string> Get(string name) => _attributes.TryGetValue(Canonical(name), out var v) ? v : [];

    public bool Has(string name) => _attributes.ContainsKey(Canonical(name));

    /// <summary>Equality per the attribute's matching rule: DN match for DN-valued attributes, case-ignore otherwise.</summary>
    public static bool ValueEquals(string attribute, string stored, string asserted)
    {
        if (IsDnValued(attribute))
            return DistinguishedName.TryParse(stored, out var a) && DistinguishedName.TryParse(asserted, out var b) && a.Equals(b);
        return string.Equals(Fold(stored), Fold(asserted), StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Insignificant-space handling of caseIgnoreMatch (RFC 4518, simplified).</summary>
    public static string Fold(string value) => string.Join(' ', value.Split(' ', StringSplitOptions.RemoveEmptyEntries));
}
