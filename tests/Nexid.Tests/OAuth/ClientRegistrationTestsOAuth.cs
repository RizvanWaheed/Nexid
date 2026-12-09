using System.Net;
using System.Text.Json;
using Nexid.Protocol.OAuth.Application.Contracts;
using Nexid.Protocol.OAuth.Domain;
using Nexid.Protocol.OAuth.Infrastructure.Adapters;

namespace Nexid.Tests.OAuth;

/// <summary>Self-registered clients: RFC 7591 metadata rules, client ID metadata documents, initial access tokens, SSRF guard.</summary>
public sealed class ClientRegistrationTestsOAuth
{
    [Theory]
    [InlineData("https://app.contoso.com/callback", true)]
    [InlineData("http://127.0.0.1:33418/callback", true)]
    [InlineData("http://[::1]/cb", true)]
    [InlineData("http://localhost:8080/cb", true)]
    [InlineData("http://app.contoso.com/callback", false)]          // plain http off loopback
    [InlineData("https://app.contoso.com/cb#frag", false)]
    [InlineData("https://user:pw@app.contoso.com/cb", false)]
    [InlineData("com.contoso.app:/callback", false)]                // custom schemes are not accepted from strangers
    [InlineData("javascript:alert(1)", false)]
    [InlineData("not a uri", false)]
    public void Redirect_uris_are_https_or_loopback(string uri, bool allowed) => Assert.Equal(allowed, SelfRegistrationRules.IsAllowedRedirect(uri));

    [Fact]
    public void Only_public_code_clients_are_accepted()
    {
        string[] redirect = ["https://app.contoso.com/cb"];
        Assert.Null(SelfRegistrationRules.Validate(redirect, null, null, null));
        Assert.Null(SelfRegistrationRules.Validate(redirect, ["authorization_code", "refresh_token"], ["code"], "none"));
        Assert.Equal("invalid_redirect_uri", SelfRegistrationRules.Validate([], null, null, null)?.Error);
        Assert.Equal("invalid_redirect_uri", SelfRegistrationRules.Validate(Enumerable.Range(0, 11).Select(i => $"https://a.com/{i}").ToList(), null, null, null)?.Error);
        Assert.Equal("invalid_client_metadata", SelfRegistrationRules.Validate(redirect, null, null, "client_secret_basic")?.Error);
        Assert.Equal("invalid_client_metadata", SelfRegistrationRules.Validate(redirect, ["client_credentials"], null, null)?.Error);
        Assert.Equal("invalid_client_metadata", SelfRegistrationRules.Validate(redirect, ["implicit"], null, null)?.Error);
        Assert.Equal("invalid_client_metadata", SelfRegistrationRules.Validate(redirect, null, ["token"], null)?.Error);
    }

    [Fact]
    public void Scopes_are_limited_to_base_scopes_and_open_resources()
    {
        string[] open = ["mcp:tools"];
        Assert.Equal(new[] { "openid", "mcp:tools" }, SelfRegistrationRules.Scopes("openid mcp:tools orders.write authz.admin", open));
        Assert.Equal(new[] { "email", "mcp:tools", "offline_access", "openid", "profile" }, SelfRegistrationRules.Scopes(null, open));
        Assert.Empty(SelfRegistrationRules.Scopes("orders.write", open));
    }

    [Theory]
    [InlineData("https://app.contoso.com/oauth/client.json", null, true)]
    [InlineData("https://app.contoso.com/", null, false)]                       // needs a path
    [InlineData("https://app.contoso.com/client.json?v=1", null, false)]
    [InlineData("https://app.contoso.com/client.json#x", null, false)]
    [InlineData("http://app.contoso.com/client.json", null, false)]
    [InlineData("dyn_abc", null, false)]
    [InlineData("https://app.contoso.com/client.json", "contoso.com", true)]    // subdomain of a trusted domain
    [InlineData("https://contoso.com/client.json", "contoso.com", true)]
    [InlineData("https://evilcontoso.com/client.json", "contoso.com", false)]
    [InlineData("https://contoso.com.evil.io/client.json", "contoso.com", false)]
    public void Metadata_document_urls(string clientId, string? trusted, bool accepted) =>
        Assert.Equal(accepted, SelfRegistrationRules.IsMetadataDocumentUrl(clientId, trusted is null ? null : [trusted]));

    [Theory]
    [InlineData("10.0.0.5", false)]
    [InlineData("172.20.1.1", false)]
    [InlineData("192.168.1.1", false)]
    [InlineData("127.0.0.1", false)]
    [InlineData("169.254.169.254", false)]   // cloud metadata service
    [InlineData("100.64.0.1", false)]
    [InlineData("0.0.0.0", false)]
    [InlineData("224.0.0.1", false)]
    [InlineData("::1", false)]
    [InlineData("fe80::1", false)]
    [InlineData("fd00::1", false)]
    [InlineData("::ffff:10.0.0.1", false)]   // IPv4-mapped private address
    [InlineData("2001:db8::1", false)]
    [InlineData("8.8.8.8", true)]
    [InlineData("172.32.0.1", true)]
    [InlineData("2606:4700:4700::1111", true)]
    public void Metadata_documents_are_never_fetched_from_private_addresses(string address, bool reachable) =>
        Assert.Equal(reachable, ClientMetadataFetcherAdapters.IsPublic(IPAddress.Parse(address)));

    [Fact]
    public void Initial_access_tokens_expire_run_out_and_are_revoked()
    {
        var now = DateTimeOffset.UtcNow;
        var token = new InitialAccessToken { Name = "partner", TokenHash = "x", ExpiresAt = now.AddDays(1), MaxUses = 2 };
        Assert.True(token.IsUsable(now));
        token.Uses = 2;
        Assert.False(token.IsUsable(now));
        token.Uses = 0;
        Assert.False(token.IsUsable(now.AddDays(2)));
        token.RevokedAt = now;
        Assert.False(token.IsUsable(now));
        Assert.True(new InitialAccessToken { Name = "forever", TokenHash = "y" }.IsUsable(now.AddYears(10)));
    }

    [Fact]
    public void Registration_requests_use_the_rfc_7591_names()
    {
        var request = JsonSerializer.Deserialize<ClientRegistrationRequestContracts>("""
            {"client_name":"Agent","redirect_uris":["https://a.com/cb"],"grant_types":["authorization_code"],
             "token_endpoint_auth_method":"none","software_id":"agent","client_id":"https://a.com/client.json"}
            """)!;
        Assert.Equal("Agent", request.ClientName);
        Assert.Equal(new[] { "https://a.com/cb" }, request.RedirectUris!);
        Assert.Equal("none", request.TokenEndpointAuthMethod);
        Assert.Equal("https://a.com/client.json", request.ClientId);
    }

    [Theory]
    [InlineData("off", true)]
    [InlineData("token", true)]
    [InlineData("open", true)]
    [InlineData("OPEN", false)]
    [InlineData(null, false)]
    public void Registration_modes(string? mode, bool valid) => Assert.Equal(valid, RegistrationPolicy.IsMode(mode));

    [Fact]
    public void Secure_defaults()
    {
        var policy = new RegistrationPolicy();
        Assert.Equal(RegistrationPolicy.ModeToken, policy.Mode);
        Assert.False(policy.ClientMetadataDocuments);
        Assert.Equal(30, policy.UnusedClientDays);
    }
}
