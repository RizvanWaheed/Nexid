using Nexid.Tenant.Application.Services;

namespace Nexid.Tests.Tenancy;

public sealed class SlugRulesTestsTenancy
{
    [Theory]
    [InlineData("acme", true)]
    [InlineData("acme-br", true)]
    [InlineData("-acme", false)]
    [InlineData("Acme", false)]
    [InlineData("ab", false)]
    [InlineData("admin", false)]
    [InlineData("internal", false)]
    public void Tenant_slugs_are_validated(string slug, bool valid) =>
        Assert.Equal(valid, SlugRulesServices.Validate(slug) is null);

    [Theory]
    [InlineData("/connect/authorize?client_id=acme-reference&scope=openid", "acme-reference")]
    [InlineData("/account", null)]
    [InlineData(null, null)]
    public void Client_id_is_extracted_from_return_url(string? url, string? expected) =>
        Assert.Equal(expected, ReturnUrlParserServices.ExtractClientId(url));
}
