namespace Nexid.Auth.Kerberos.Domain;

/// <summary>An authenticated Kerberos principal, e.g. <c>alice@CORP.EXAMPLE.COM</c>. NTLM identities (DOMAIN\user) are rejected.</summary>
public sealed record KerberosPrincipal(string Name, string Realm)
{
    public static KerberosPrincipal? Parse(string? identity)
    {
        if (string.IsNullOrWhiteSpace(identity) || identity.Contains('\\')) return null;
        var at = identity.LastIndexOf('@');
        if (at <= 0 || at == identity.Length - 1) return null;
        var name = identity[..at];
        // Service principals (HTTP/host@REALM) never sign in interactively.
        return name.Contains('/') ? null : new KerberosPrincipal(name, identity[(at + 1)..].ToUpperInvariant());
    }

    public override string ToString() => $"{Name}@{Realm}";
}
