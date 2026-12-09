using Nexid.Tenant.Application.Services;
using Nexid.Tenant.Domain;

namespace Nexid.Tests.Tenancy;

/// <summary>Home-realm discovery: domain normalisation and which e-mail addresses a route sends to the identity provider.</summary>
public sealed class DomainRoutingTestsTenancy
{
    [Theory]
    [InlineData("Contoso.COM.", "contoso.com")]
    [InlineData("@contoso.com", "contoso.com")]
    [InlineData("eu.contoso.co.uk", "eu.contoso.co.uk")]
    [InlineData("bücher.de", "xn--bcher-kva.de")]
    [InlineData("localhost", null)]       // a single label
    [InlineData("*.contoso.com", null)]   // no wildcards: use IncludeSubdomains
    [InlineData("-bad.com", null)]
    [InlineData("contoso.c", null)]
    [InlineData("", null)]
    public void Domains_are_normalised(string input, string? expected) =>
        Assert.Equal(expected, DomainNameServices.Normalize(input));

    [Theory]
    [InlineData("Alice@Contoso.com", "contoso.com")]
    [InlineData("\"odd@name\"@contoso.com", "contoso.com")]
    [InlineData("alice@", null)]
    [InlineData("@contoso.com", null)]
    [InlineData("alice", null)]
    public void The_domain_of_an_email_address(string email, string? expected) =>
        Assert.Equal(expected, DomainNameServices.OfEmail(email));

    private static DomainRoute Route(bool subdomains) => new()
    {
        Domain = "contoso.com", IncludeSubdomains = subdomains, ProviderKind = "oidc", ProviderId = Guid.NewGuid(), VerificationToken = "t",
    };

    [Theory]
    [InlineData(false, "contoso.com", true)]
    [InlineData(false, "eu.contoso.com", false)]
    [InlineData(true, "eu.contoso.com", true)]
    [InlineData(true, "evilcontoso.com", false)]   // a suffix is not a subdomain
    [InlineData(true, "contoso.com.evil.io", false)]
    public void Routes_match_their_domain_and_optionally_its_subdomains(bool subdomains, string domain, bool matches) =>
        Assert.Equal(matches, Route(subdomains).Matches(domain));

    [Fact]
    public void Unverified_routes_are_inactive_when_verification_is_required()
    {
        var route = Route(false);
        Assert.False(route.IsActive(requireVerification: true));
        Assert.True(route.IsActive(requireVerification: false));
        route.VerifiedAt = DateTimeOffset.UtcNow;
        Assert.True(route.IsActive(requireVerification: true));
    }

    [Fact]
    public void Sign_in_starts_at_the_providers_challenge()
    {
        var route = Route(false);
        Assert.Equal($"/api/auth/external/{route.ProviderId}", route.StartPath);
        route.ProviderKind = "saml";
        Assert.Equal($"/api/auth/saml/{route.ProviderId}", route.StartPath);
    }
}
