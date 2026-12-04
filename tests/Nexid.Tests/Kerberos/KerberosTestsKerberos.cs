using Nexid.Auth.Kerberos.Domain;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Tests.Kerberos;

public sealed class KerberosTestsKerberos
{
    [Theory]
    [InlineData("alice@CORP.EXAMPLE.COM", "alice", "CORP.EXAMPLE.COM")]
    [InlineData("bob@corp.example.com", "bob", "CORP.EXAMPLE.COM")]
    public void Principals_parse(string identity, string name, string realm)
    {
        var p = KerberosPrincipal.Parse(identity)!;
        Assert.Equal((name, realm), (p.Name, p.Realm));
    }

    [Theory]
    [InlineData(@"CORP\alice")]
    [InlineData("HTTP/idp.example.com@CORP.EXAMPLE.COM")]
    [InlineData("alice")]
    [InlineData(null)]
    public void Ntlm_service_and_bare_names_are_rejected(string? identity) => Assert.Null(KerberosPrincipal.Parse(identity));

    [Fact]
    public void Realm_mappings()
    {
        var p = KerberosPrincipal.Parse("Alice@CORP.EXAMPLE.COM")!;
        Assert.Equal("alice@corp.example.com", new KerberosRealm { Realm = "CORP.EXAMPLE.COM" }.LoginFor(p));
        Assert.Equal("Alice", new KerberosRealm { Realm = "CORP.EXAMPLE.COM", UserMapping = KerberosUserMapping.NameAsUserName }.LoginFor(p));
        Assert.Equal("Alice@example.com",
            new KerberosRealm { Realm = "CORP.EXAMPLE.COM", UserMapping = KerberosUserMapping.NameWithEmailDomain, EmailDomain = "example.com" }.LoginFor(p));
        Assert.Throws<DomainValidationExceptionDomain>(new KerberosRealm { Realm = "not a realm!" }.Validate);
    }
}
