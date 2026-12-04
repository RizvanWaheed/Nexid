using Nexid.Auth.Contracts;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.LdapServer.Application.Contracts;
using Nexid.Protocol.LdapServer.Domain;

namespace Nexid.Protocol.LdapServer.Application.Services;

/// <summary>Projects a directory snapshot into the application's subtree (inetOrgPerson users, groupOfNames groups).</summary>
public static class LdapTreeBuilderServices
{
    public static LdapTreeContracts Build(LdapDit dit, TenantInfoTenancy tenant, LdapApplicationConfig config, DirectoryViewContracts view)
    {
        var released = new HashSet<string>(config.ReleasedAttributes, StringComparer.OrdinalIgnoreCase);
        var org = config.Organization;
        var entries = new List<DirectoryEntry>
        {
            new DirectoryEntry(dit.Suffix).Add("objectClass", ["top", "domain"]).Add("dc", dit.Suffix.Rdns.FirstOrDefault()?.Value),
            new DirectoryEntry(dit.Tenant(tenant.Slug)).Add("objectClass", ["top", "domain"]).Add("dc", tenant.Slug).Add("description", tenant.Name),
            new DirectoryEntry(dit.Application(tenant.Slug, org)).Add("objectClass", ["top", "organization"]).Add("o", org),
            new DirectoryEntry(dit.Users(tenant.Slug, org)).Add("objectClass", ["top", "organizationalUnit"]).Add("ou", "users"),
            new DirectoryEntry(dit.Groups(tenant.Slug, org)).Add("objectClass", ["top", "organizationalUnit"]).Add("ou", "groups"),
        };

        var groupDns = view.Groups.ToDictionary(g => g.Id, g => dit.Group(tenant.Slug, org, g.Name).ToString());
        var userDns = new Dictionary<Guid, string>();
        var members = view.Groups.ToDictionary(g => g.Id, _ => new List<string>());

        foreach (var u in view.Users)
        {
            var dn = dit.User(tenant.Slug, org, u.UserName);
            userDns[u.Id] = dn.ToString();
            var e = new DirectoryEntry(dn)
                .Add("objectClass", ["top", "person", "organizationalPerson", "inetOrgPerson"])
                .Add("uid", u.UserName)
                .Add("cn", u.DisplayName)
                .Add("entryUUID", u.Id.ToString());
            // person requires sn: fall back to the display name when the family name is unknown.
            e.Add("sn", released.Contains("sn") ? u.FamilyName ?? u.DisplayName : u.DisplayName);
            void Release(string attribute, IEnumerable<string?> values)
            {
                if (released.Contains(attribute)) e.Add(attribute, values);
            }
            Release("mail", [u.Email]);
            Release("givenName", [u.GivenName]);
            Release("displayName", [u.DisplayName]);
            Release("title", [u.JobTitle]);
            Release("departmentNumber", [u.Department]);
            Release("telephoneNumber", [u.PhoneNumber]);
            Release("preferredLanguage", [u.Locale]);
            Release("employeeNumber", [u.ExternalId]);
            Release("nexidRole", u.Roles);
            Release("memberOf", u.GroupIds.Where(groupDns.ContainsKey).Select(id => groupDns[id]));
            foreach (var g in u.GroupIds)
                if (members.TryGetValue(g, out var list)) list.Add(dn.ToString());
            entries.Add(e);
        }

        foreach (var g in view.Groups)
            entries.Add(new DirectoryEntry(DistinguishedName.Parse(groupDns[g.Id]))
                .Add("objectClass", ["top", "groupOfNames"])
                .Add("cn", g.Name)
                .Add("description", g.Description)
                .Add("entryUUID", g.Id.ToString())
                .Add("member", members[g.Id]));

        return new LdapTreeContracts(entries, view.GeneratedAt);
    }

    public static DirectoryEntry RootDse(LdapDit dit, bool tlsAvailable)
    {
        var e = new DirectoryEntry(DistinguishedName.Root)
            .Add("objectClass", ["top"])
            .Add("namingContexts", dit.Suffix.ToString())
            .Add("supportedLDAPVersion", "3")
            .Add("supportedControl", LdapControlContracts.PagedResults)
            .Add("supportedExtension", LdapExtendedRequestContracts.WhoAmI)
            .Add("supportedSASLMechanisms", Array.Empty<string>())
            .Add("vendorName", "Nexid")
            .Add("vendorVersion", "1.0");
        if (tlsAvailable) e.Add("supportedExtension", LdapExtendedRequestContracts.StartTls);
        return e;
    }
}
