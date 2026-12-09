using Microsoft.Extensions.Options;
using Nexid.AspNetCore.ResourceServer;
using Nexid.Auth;
using Nexid.Auth.SharedKernel;
using Nexid.Protocol.OAuth.Application.Options;
using Nexid.Protocol.OAuth.Application.Services;
using Nexid.Protocol.OAuth.Domain;
using Nexid.Protocols.OpenIddict;

namespace Nexid.Tests.OAuth;

/// <summary>RFC 9728 protected-resource metadata: well-known locations, documents and WWW-Authenticate challenges.</summary>
public sealed class ProtectedResourceMetadataTestsOAuth
{
    [Theory]
    [InlineData("https://mcp.contoso.com/mcp", "https://mcp.contoso.com/.well-known/oauth-protected-resource/mcp")]
    [InlineData("https://mcp.contoso.com", "https://mcp.contoso.com/.well-known/oauth-protected-resource")]
    [InlineData("https://api.contoso.com:8443/v1/orders", "https://api.contoso.com:8443/.well-known/oauth-protected-resource/v1/orders")]
    [InlineData("http://localhost:7010/mcp", "http://localhost:7010/.well-known/oauth-protected-resource/mcp")]
    public void The_metadata_url_inserts_the_well_known_suffix_before_the_path(string identifier, string expected) =>
        Assert.Equal(expected, ResourceIdentifier.MetadataUrl(identifier));

    [Theory]
    [InlineData("HTTPS://MCP.Contoso.com:443/")]
    [InlineData("https://mcp.contoso.com/mcp")]
    [InlineData("http://localhost:7010/mcp")]
    [InlineData("https://x.example.com/?q=1")]
    [InlineData("http://api.example.com")]
    public void The_package_and_nexid_agree_on_canonical_identifiers(string identifier) =>
        Assert.Equal(ResourceIndicatorDomain.Normalize(identifier), ResourceIdentifier.Normalize(identifier));

    [Fact]
    public void Challenges_point_to_the_metadata_and_name_missing_scopes()
    {
        const string url = "https://mcp.contoso.com/.well-known/oauth-protected-resource/mcp";
        Assert.Equal($"Bearer resource_metadata=\"{url}\"", BearerChallenge.Unauthorized(url));
        Assert.Equal($"Bearer resource_metadata=\"{url}\", error=\"invalid_token\", error_description=\"The audience 'x' is invalid\"",
            BearerChallenge.Unauthorized(url, "invalid_token", "The audience 'x' is invalid"));
        Assert.Equal($"Bearer resource_metadata=\"{url}\", error=\"insufficient_scope\", error_description=\"The access token does not have the scopes this request needs.\", scope=\"mcp:tools mcp:admin\"",
            BearerChallenge.InsufficientScope(url, ["mcp:tools", "mcp:admin"]));
        Assert.Contains("\\\"", BearerChallenge.Unauthorized(url, "invalid_token", "a \"quoted\" reason"));
    }

    [Fact]
    public void The_package_builds_the_document_from_its_options()
    {
        var document = ProtectedResourceMetadata.Local(new NexidResourceServerOptions
        {
            Authority = "https://id.contoso.com", Resource = "https://mcp.contoso.com/mcp", Scopes = ["mcp:tools"], ResourceName = "Contoso MCP",
            DocumentationUrl = "https://docs.contoso.com/mcp",
        });
        Assert.Equal("https://mcp.contoso.com/mcp", document["resource"]!.GetValue<string>());
        Assert.Equal("https://id.contoso.com/", document["authorization_servers"]![0]!.GetValue<string>());
        Assert.Equal("mcp:tools", document["scopes_supported"]![0]!.GetValue<string>());
        Assert.Equal("header", document["bearer_methods_supported"]![0]!.GetValue<string>());
        Assert.Equal("Contoso MCP", document["resource_name"]!.GetValue<string>());
        Assert.Equal("https://docs.contoso.com/mcp", document["resource_documentation"]!.GetValue<string>());
        Assert.Null(document["resource_policy_uri"]);
    }

    [Fact]
    public void Nexid_publishes_its_own_apis_at_their_well_known_locations()
    {
        var resources = new ApiResourceService(null!, null!, Options.Create(new ResourceCatalogOptions()),
            Options.Create(new NexidOptions { PublicOrigin = "https://id.contoso.com" }), null!, null!, null!);
        var metadata = new ProtectedResourceMetadataService(resources, null!, null!);

        var authz = metadata.BuiltIn("v1")!;
        Assert.Equal("https://id.contoso.com/v1", authz["resource"]);
        Assert.Equal(new[] { "https://id.contoso.com/" }, (string[])authz["authorization_servers"]);
        Assert.Contains("authz.check", (IEnumerable<string>)authz["scopes_supported"]);
        Assert.Equal("https://id.contoso.com/v1/biometrics", metadata.BuiltIn("/v1/biometrics/")!["resource"]);
        Assert.Equal("https://id.contoso.com/access/v1", metadata.BuiltIn("access/v1")!["resource"]);
        Assert.Null(metadata.BuiltIn("v2"));
        Assert.Null(metadata.BuiltIn(null));
    }

    [Fact]
    public void Discovery_lists_the_same_apis_the_oauth_service_publishes() =>
        Assert.Equal(NexidApiResource.All.Select(a => a.Path), NexidScopes.ProtectedResourcePaths);

    [Fact]
    public void Built_in_resources_do_not_widen_nexid_scopes() =>
        Assert.All(NexidApiResource.All.SelectMany(a => a.Scopes), s => Assert.True(ApiResourcePolicy.IsReserved(s)));
}
