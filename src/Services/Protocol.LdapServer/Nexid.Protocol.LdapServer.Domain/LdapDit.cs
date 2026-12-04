namespace Nexid.Protocol.LdapServer.Domain;

/// <summary>
/// Directory information tree. Each LDAP application sees only its own subtree, so attribute release and user assignment
/// are enforced per application:
/// <code>
/// {suffix}                                   e.g. dc=nexid
///   dc={tenant}
///     o={application}
///       cn={service account}                  bind identity of the application
///       ou=users   → uid={user name}
///       ou=groups  → cn={group name}
/// </code>
/// </summary>
public sealed class LdapDit(DistinguishedName suffix)
{
    public DistinguishedName Suffix { get; } = suffix;

    public DistinguishedName Tenant(string tenant) => Suffix.Child("dc", tenant);
    public DistinguishedName Application(string tenant, string org) => Tenant(tenant).Child("o", org);
    public DistinguishedName Users(string tenant, string org) => Application(tenant, org).Child("ou", "users");
    public DistinguishedName Groups(string tenant, string org) => Application(tenant, org).Child("ou", "groups");
    public DistinguishedName User(string tenant, string org, string uid) => Users(tenant, org).Child("uid", uid);
    public DistinguishedName Group(string tenant, string org, string name) => Groups(tenant, org).Child("cn", name);
    public DistinguishedName ServiceAccount(string tenant, string org, string name) => Application(tenant, org).Child("cn", name);

    public DitLocation Locate(DistinguishedName dn)
    {
        if (dn.IsRoot) return new DitLocation(DitNodeKind.RootDse);
        if (!dn.IsWithin(Suffix)) return new DitLocation(DitNodeKind.Outside);
        var path = dn.Rdns.Take(dn.Depth - Suffix.Depth).Reverse().ToList(); // top-down below the suffix
        bool Is(int i, string type) => string.Equals(path[i].Type, type, StringComparison.OrdinalIgnoreCase);

        if (path.Count == 0) return new DitLocation(DitNodeKind.Suffix);
        if (!Is(0, "dc")) return new DitLocation(DitNodeKind.Outside);
        var tenant = path[0].Value;
        if (path.Count == 1) return new DitLocation(DitNodeKind.Tenant, tenant);
        if (!Is(1, "o")) return new DitLocation(DitNodeKind.Outside);
        var org = path[1].Value;
        if (path.Count == 2) return new DitLocation(DitNodeKind.Application, tenant, org);
        if (path.Count == 3 && Is(2, "cn")) return new DitLocation(DitNodeKind.ServiceAccount, tenant, org, path[2].Value);
        if (!Is(2, "ou")) return new DitLocation(DitNodeKind.Outside);
        var container = path[2].Value.ToLowerInvariant();
        if (path.Count == 3)
            return container switch
            {
                "users" => new DitLocation(DitNodeKind.UsersContainer, tenant, org),
                "groups" => new DitLocation(DitNodeKind.GroupsContainer, tenant, org),
                _ => new DitLocation(DitNodeKind.Outside),
            };
        if (path.Count == 4 && container == "users" && Is(3, "uid")) return new DitLocation(DitNodeKind.User, tenant, org, path[3].Value);
        if (path.Count == 4 && container == "groups" && Is(3, "cn")) return new DitLocation(DitNodeKind.Group, tenant, org, path[3].Value);
        return new DitLocation(DitNodeKind.Outside);
    }
}
