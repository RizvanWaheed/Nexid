using Nexid.Auth.Ldap.Infrastructure.Services;
using Nexid.Directory.Application.Services;

namespace Nexid.Tests.Directory;

public sealed class LdapTestsDirectory
{
    [Theory]
    [InlineData("john*)(uid=*", @"john\2a\29\28uid=\2a")]
    [InlineData(@"DOMAIN\user", @"DOMAIN\5cuser")]
    [InlineData("plain", "plain")]
    public void Filter_values_are_escaped(string input, string expected) =>
        Assert.Equal(expected, LdapDirectoryClientServices.EscapeFilter(input));

    [Theory]
    [InlineData(@"CN=Finance\, EMEA,OU=Groups,DC=corp,DC=local", "Finance, EMEA")]
    [InlineData("CN=Admins,DC=corp", "Admins")]
    [InlineData("Admins", "Admins")]
    public void Common_name_is_extracted_from_dn(string dn, string expected) =>
        Assert.Equal(expected, DistinguishedNameServices.CommonName(dn));
}
