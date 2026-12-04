using Nexid.Protocol.LdapServer.Domain;
using Nexid.Protocol.LdapServer.Domain.Filters;

namespace Nexid.Tests.LdapServer;

public sealed class LdapFilterTestsLdapServer
{
    private static readonly DirectoryEntry Alice = new DirectoryEntry(DistinguishedName.Parse("uid=alice,ou=users,o=vpn,dc=acme,dc=nexid"))
        .Add("objectClass", ["top", "person", "inetOrgPerson"])
        .Add("uid", "alice")
        .Add("cn", "Alice  Smith")
        .Add("mail", "Alice@Example.com")
        .Add("memberOf", "cn=staff,ou=groups,o=vpn,dc=acme,dc=nexid");

    [Fact]
    public void Equality_is_case_and_space_insensitive_and_aliases_resolve()
    {
        Assert.True(new EqualityFilter("MAIL", "alice@example.com").Matches(Alice));
        Assert.True(new EqualityFilter("commonName", "alice smith").Matches(Alice));
        Assert.True(new EqualityFilter("memberOf", "CN=Staff, OU=Groups,o=vpn,dc=acme,dc=nexid").Matches(Alice));
    }

    [Fact]
    public void Substrings_presence_and_boolean_logic()
    {
        Assert.True(new SubstringFilter("mail", "ali", ["@ex"], ".com").Matches(Alice));
        Assert.False(new SubstringFilter("mail", "bob", [], null).Matches(Alice));
        Assert.True(new AndFilter([new PresentFilter("objectClass"), new EqualityFilter("uid", "alice")]).Matches(Alice));
        Assert.True(new OrFilter([new EqualityFilter("uid", "bob"), new EqualityFilter("uid", "alice")]).Matches(Alice));
        Assert.False(new NotFilter(new EqualityFilter("uid", "alice")).Matches(Alice));
    }

    [Fact]
    public void Unknown_matching_rules_are_undefined_and_not_of_undefined_stays_undefined()
    {
        var unknown = new ExtensibleFilter("1.2.3.4", "uid", "alice", false);
        Assert.Null(unknown.Matches(Alice));
        Assert.Null(new NotFilter(unknown).Matches(Alice));
        Assert.True(new ExtensibleFilter("1.2.840.113556.1.4.1941", "memberOf", "cn=staff,ou=groups,o=vpn,dc=acme,dc=nexid", false).Matches(Alice));
    }
}
