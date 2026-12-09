using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;
using Nexid.Protocol.OAuth.Domain;
using Nexid.Protocols.OpenIddict.Audiences;

namespace Nexid.Tests.OAuth;

/// <summary>RFC 8707 resource indicators: canonical identifiers, strict per-client validation and one audience per token.</summary>
public sealed class ResourceIndicatorTestsOAuth
{
    [Theory]
    [InlineData("https://mcp.example.com", "https://mcp.example.com")]
    [InlineData("HTTPS://MCP.Example.COM:443/", "https://mcp.example.com")]
    [InlineData("https://mcp.example.com/mcp", "https://mcp.example.com/mcp")]
    [InlineData("https://api.example.com:8443/v1", "https://api.example.com:8443/v1")]
    [InlineData("http://localhost:3000/mcp", "http://localhost:3000/mcp")]
    [InlineData("urn:example:orders", "urn:example:orders")]
    [InlineData("http://api.example.com", null)]          // plain http only on loopback
    [InlineData("https://api.example.com/#frag", null)]   // no fragment (RFC 8707 §2)
    [InlineData("https://api.example.com/?a=1", null)]    // no query
    [InlineData("https://user:pw@api.example.com", null)]
    [InlineData("/relative", null)]
    [InlineData("ftp://api.example.com", null)]
    [InlineData("", null)]
    public void Identifiers_are_canonical(string input, string? expected) => Assert.Equal(expected, ResourceIndicatorDomain.Normalize(input));

    [Theory]
    [InlineData("mcp:tools", true)]
    [InlineData("orders.read", true)]
    [InlineData("files/write", true)]
    [InlineData("has space", false)]
    [InlineData("quote\"", false)]
    [InlineData("", false)]
    public void Scope_names(string scope, bool valid) => Assert.Equal(valid, ResourceIndicatorDomain.IsValidScope(scope));

    [Fact]
    public void Resources_cannot_claim_nexid_scopes()
    {
        Assert.Throws<DomainValidationExceptionDomain>(() => ApiResourcePolicy.Validate("https://api.example.com", "API", ["openid"]));
        Assert.Throws<DomainValidationExceptionDomain>(() => ApiResourcePolicy.Validate("https://api.example.com", "API", ["authz.check"]));
        Assert.Throws<DomainValidationExceptionDomain>(() => ApiResourcePolicy.Validate("https://api.example.com/#x", "API", []));
        Assert.Throws<DomainValidationExceptionDomain>(() => ApiResourcePolicy.Validate("https://api.example.com", " ", []));
        var (identifier, scopes) = ApiResourcePolicy.Validate("HTTPS://API.example.com/", "API", ["orders.read", "orders.read", " orders.write "]);
        Assert.Equal("https://api.example.com", identifier);
        Assert.Equal(new[] { "orders.read", "orders.write" }, scopes);
    }

    private static readonly IReadOnlyDictionary<string, IReadOnlyList<string>> Permitted = new Dictionary<string, IReadOnlyList<string>>
    {
        ["https://mcp.example.com"] = ["mcp:tools", "mcp:resources"],
        ["https://orders.example.com"] = ["orders.read"],
    };

    [Fact]
    public void Authorization_requests_may_name_several_permitted_resources()
    {
        Assert.Null(ResourceSelectionAudiences.ValidateAuthorization(["https://mcp.example.com", "https://ORDERS.example.com/"], Permitted));
        Assert.Equal(ResourceGrantAudiences.InvalidTarget, ResourceSelectionAudiences.ValidateAuthorization(["https://other.example.com"], Permitted)?.Error);
        Assert.Equal(ResourceGrantAudiences.InvalidTarget, ResourceSelectionAudiences.ValidateAuthorization(["not a uri"], Permitted)?.Error);
    }

    [Fact]
    public void A_token_gets_one_audience_and_only_that_resources_scopes()
    {
        var selection = ResourceSelectionAudiences.Select(["https://mcp.example.com"], [], ["openid", "offline_access", "profile", "mcp:tools", "orders.read"], Permitted);
        Assert.Null(selection.Error);
        Assert.Equal("https://mcp.example.com", selection.Resource);
        Assert.Equal(new[] { "openid", "offline_access", "mcp:tools" }, selection.Scopes);
    }

    [Fact]
    public void Several_resources_in_one_token_request_are_refused()
    {
        var selection = ResourceSelectionAudiences.Select(["https://mcp.example.com", "https://orders.example.com"], [], ["mcp:tools"], Permitted);
        Assert.Equal(ResourceGrantAudiences.InvalidTarget, selection.Error);
    }

    [Fact]
    public void Token_requests_stay_within_the_authorized_resources()
    {
        var granted = new[] { "https://mcp.example.com", "https://orders.example.com" };
        Assert.Equal("https://orders.example.com", ResourceSelectionAudiences.Select(["https://orders.example.com"], granted, ["orders.read"], Permitted).Resource);
        // Several were authorized and none is named: the client must choose.
        Assert.Equal(ResourceGrantAudiences.InvalidTarget, ResourceSelectionAudiences.Select([], granted, ["orders.read"], Permitted).Error);
        // Only one was authorized: it is implied.
        Assert.Equal("https://mcp.example.com", ResourceSelectionAudiences.Select([], ["https://mcp.example.com"], ["mcp:tools"], Permitted).Resource);
        // Not part of the authorization.
        Assert.Equal(ResourceGrantAudiences.InvalidTarget,
            ResourceSelectionAudiences.Select(["https://orders.example.com"], ["https://mcp.example.com"], ["orders.read"], Permitted).Error);
        // A grant withdrawn from the client since the authorization.
        Assert.Equal(ResourceGrantAudiences.InvalidTarget,
            ResourceSelectionAudiences.Select([], ["https://gone.example.com"], ["x"], Permitted).Error);
    }

    [Fact]
    public void Without_resource_indicators_nothing_changes()
    {
        var selection = ResourceSelectionAudiences.Select([], [], ["openid", "authz.check"], Permitted);
        Assert.Null(selection.Error);
        Assert.Null(selection.Resource);
        Assert.Equal(new[] { "openid", "authz.check" }, selection.Scopes);
    }

    [Fact]
    public void Client_resources_round_trip_through_the_openiddict_setting()
    {
        var json = ResourceGrantAudiences.Serialize(Permitted);
        var parsed = ResourceGrantAudiences.Parse(json);
        Assert.Equal(new[] { "mcp:resources", "mcp:tools" }, parsed["https://mcp.example.com"]);
        Assert.Empty(ResourceGrantAudiences.Parse("not json"));
        Assert.Empty(ResourceGrantAudiences.Parse(null));
    }
}
