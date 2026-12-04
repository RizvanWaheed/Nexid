using System.Security.Claims;
using Nexid.Authz.Client.AspNetCore;

namespace Nexid.Authz.Tests.Decision;

public sealed class SdkTestsDecision
{
    private static ClaimsPrincipal Principal(params (string Type, string Value)[] claims) =>
        new(new ClaimsIdentity(claims.Select(c => new Claim(c.Type, c.Value)), "Bearer"));

    [Fact]
    public void User_tokens_become_user_subjects_with_tenant_and_groups()
    {
        var s = AccessSubjectsAspNetCore.From(Principal(("sub", "u-1"), ("client_id", "web"), ("tenant_id", "t-1"), ("groups", "finance")))!;
        Assert.Equal(("user", "u-1"), (s.Type, s.Id));
        Assert.Equal("t-1", s.Properties!["tenant_id"]);
    }

    [Fact]
    public void Client_credentials_tokens_become_client_subjects()
    {
        var s = AccessSubjectsAspNetCore.From(Principal(("sub", "billing-job"), ("client_id", "billing-job")))!;
        Assert.Equal(("client", "billing-job"), (s.Type, s.Id));
    }

    [Fact]
    public void Anonymous_callers_have_no_subject() =>
        Assert.Null(AccessSubjectsAspNetCore.From(new ClaimsPrincipal(new ClaimsIdentity())));

    [Fact]
    public void Without_a_route_id_the_type_itself_is_the_resource() =>
        Assert.Equal("*", AccessSubjectsAspNetCore.ResourceOf(new AccessRequirementAspNetCore("create", "document"), null).Id);
}

public sealed class SdkEntitlementTestsDecision
{
    private static Nexid.Authz.Client.EntitlementsModel E(string[] permissions, string[]? denied = null, string[]? roles = null) =>
        new("user:a", roles ?? [], [], permissions, denied ?? [], new Dictionary<string, System.Text.Json.JsonElement>(), new Dictionary<string, long>());

    [Theory]
    [InlineData("document:read", "document", "read", "/", true)]
    [InlineData("document:*", "document", "delete", "/org/acme", true)]
    [InlineData("*:read", "invoice", "read", "/", true)]
    [InlineData("document:write@/org/acme/sales", "document", "write", "/org/acme/sales/q3", true)]
    [InlineData("document:write@/org/acme/sales", "document", "write", "/org/acme/salesforce", false)]
    [InlineData("document:write@/org/acme/sales", "document", "write", "/", false)]
    public void Permissions_match_patterns_and_scopes(string granted, string type, string action, string scope, bool expected) =>
        Assert.Equal(expected, E([granted]).HasPermission(type, action, scope));

    [Fact]
    public void A_denied_permission_wins() =>
        Assert.False(E(["wiki:*"], ["wiki:write"]).HasPermission("wiki:write"));

    [Fact]
    public void Scoped_roles_apply_below_their_scope() =>
        Assert.True(E([], roles: ["editor@/org/acme"]).HasRole("editor", "/org/acme/sales"));

    [Fact]
    public void Nothing_is_granted_when_unavailable() =>
        Assert.False(Nexid.Authz.Client.EntitlementsModel.None("user:a").HasPermission("document:read"));

    [Fact]
    public void Token_claims_are_read_as_repeated_or_json_array_claims()
    {
        var user = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim("sub", "u-1"), new Claim("authz_mode", "token"),
            new Claim("authz_roles", "editor"), new Claim("authz_roles", "viewer"),
            new Claim("authz_permissions", "[\"document:read\",\"document:write\"]"),
            new Claim("authz_attributes", "{\"department\":\"sales\"}"),
            new Claim("authz_rev", "{\"rbac\":7}"),
        }, "Bearer"));
        var e = Nexid.Authz.Client.EntitlementsProvider.FromClaims("user:u-1", user);
        Assert.Equal(new[] { "editor", "viewer" }, e.Roles);
        Assert.True(e.HasPermission("document:write"));
        Assert.Equal("sales", e.Attribute("department"));
        Assert.Equal(7, e.Revisions["rbac"]);
        Assert.Equal(Nexid.Authz.Client.EntitlementSourceModel.Token, e.Source);
    }
}
