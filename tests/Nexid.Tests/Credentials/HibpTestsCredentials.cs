using Nexid.Auth.Password.Infrastructure.Services;

namespace Nexid.Tests.Credentials;

public sealed class HibpTestsCredentials
{
    [Fact]
    public void Parses_matching_suffix_case_insensitively()
    {
        const string body = "0018A45C4D1DEF81644B54AB7F969B88D65:1\r\n00D4F6E8FA6EECAD2A3AA415EEC418D38EC:2\nabcdef0123456789abcdef0123456789abc:42\n";
        Assert.Equal(42, HibpClientServices.ParseCount(body, "ABCDEF0123456789ABCDEF0123456789ABC"));
        Assert.Equal(0, HibpClientServices.ParseCount(body, "FFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFF"));
    }

    [Fact]
    public void Padding_entries_with_zero_count_are_not_breaches() =>
        Assert.Equal(0, HibpClientServices.ParseCount("AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA:0", "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA"));
}
