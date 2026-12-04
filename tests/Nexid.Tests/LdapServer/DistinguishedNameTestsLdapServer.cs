using Nexid.Protocol.LdapServer.Domain;

namespace Nexid.Tests.LdapServer;

public sealed class DistinguishedNameTestsLdapServer
{
    [Fact]
    public void Parses_escapes_and_normalises()
    {
        Assert.True(DistinguishedName.TryParse(@"cn=Smith\, John ,OU=Users, dc = nexid", out var dn));
        Assert.Equal(3, dn.Depth);
        Assert.Equal("Smith, John", dn.Rdns[0].Value);
        Assert.Equal(@"cn=smith\, john,ou=users,dc=nexid", dn.Normalized);
        Assert.True(DistinguishedName.TryParse(@"cn=J\C3\BCrgen,dc=nexid", out var hex));
        Assert.Equal("Jürgen", hex.Rdns[0].Value);
    }

    [Theory]
    [InlineData("cn=a+sn=b,dc=x")]
    [InlineData("cn=#0403,dc=x")]
    [InlineData("=a,dc=x")]
    [InlineData(@"cn=a\")]
    public void Rejects_unsupported_or_invalid(string value) => Assert.False(DistinguishedName.TryParse(value, out _));

    [Fact]
    public void Ancestry_and_round_trip()
    {
        var parent = DistinguishedName.Parse("o=vpn,dc=acme,dc=nexid");
        var child = parent.Child("uid", "a,b");
        Assert.True(child.IsWithin(parent));
        Assert.False(parent.IsWithin(child));
        Assert.Equal(child, DistinguishedName.Parse(child.ToString()));
    }

    [Fact]
    public void Dit_locates_nodes()
    {
        var dit = new LdapDit(DistinguishedName.Parse("dc=nexid"));
        Assert.Equal(DitNodeKind.User, dit.Locate(DistinguishedName.Parse("uid=alice,ou=users,o=vpn,dc=acme,dc=nexid")).Kind);
        Assert.Equal(DitNodeKind.ServiceAccount, dit.Locate(DistinguishedName.Parse("cn=svc,o=vpn,dc=acme,dc=nexid")).Kind);
        Assert.Equal(DitNodeKind.Group, dit.Locate(DistinguishedName.Parse("cn=staff,ou=groups,o=vpn,dc=acme,dc=nexid")).Kind);
        Assert.Equal(DitNodeKind.Outside, dit.Locate(DistinguishedName.Parse("dc=example,dc=com")).Kind);
        var loc = dit.Locate(DistinguishedName.Parse("uid=alice,ou=users,o=vpn,dc=acme,dc=nexid"));
        Assert.Equal(("acme", "vpn", "alice"), (loc.Tenant, loc.Organization, loc.Leaf));
    }
}
