using System.Text.Json;
using Nexid.Authz.Contracts;
using Nexid.Authz.Decision.Application.Services;
using Nexid.Authz.Decision.Domain;

namespace Nexid.Authz.Tests.Decision;

public sealed class AccessProfileTestsDecision
{
    private static readonly DateTimeOffset Now = new(2026, 11, 30, 18, 0, 0, TimeSpan.Zero);

    private static AccessProfile Profile(EntitlementDelivery delivery, params string[] models) => new()
    {
        EnabledModels = [.. models], Delivery = delivery, Content = ["roles", "groups", "permissions"],
    };

    private static SubjectEntitlements Sample(int permissions = 3) => new("user:alice",
        ["editor", "viewer@/org/acme"], ["finance"], Enumerable.Range(0, permissions).Select(i => $"doc{i}:read").ToList(), ["wiki:write"],
        new Dictionary<string, JsonElement>(), new Dictionary<string, long> { ["rbac"] = 7, ["groups"] = 3 }, Now);

    [Fact]
    public void The_default_profile_is_valid_and_enables_every_model()
    {
        var p = AccessProfile.Defaults();
        Assert.Empty(AccessProfileRules.Problems(p));
        Assert.Equal(EntitlementDelivery.Api, p.Delivery);
        Assert.All(new[] { "rbac", "groups", "abac", "rebac" }, m => Assert.True(p.Enabled(m)));
    }

    [Theory]
    [InlineData(new string[0], "at least one model")]
    [InlineData(new[] { "rbac", "acl" }, "Unknown model 'acl'")]
    public void Rejects_bad_model_lists(string[] models, string expected) =>
        Assert.Contains(AccessProfileRules.Problems(Profile(EntitlementDelivery.Api, models)), p => p.Contains(expected));

    [Fact]
    public void Content_needs_a_model_that_provides_it()
    {
        var p = Profile(EntitlementDelivery.Token, "abac", "rebac");
        var problems = AccessProfileRules.Problems(p);
        Assert.Contains(problems, x => x.Contains("'roles' needs the rbac model"));
        Assert.Contains(problems, x => x.Contains("'groups' needs the groups model"));
        Assert.Contains(problems, x => x.Contains("'permissions' needs the rbac or groups model"));
    }

    [Fact]
    public void Attributes_need_names_and_bounds_are_enforced()
    {
        var p = Profile(EntitlementDelivery.Cache, "rbac", "groups", "abac");
        p.Content.Add("attributes");
        p.MaxTokenBytes = 10;
        p.CacheSeconds = 5;
        var problems = AccessProfileRules.Problems(p);
        Assert.Contains(problems, x => x.Contains("attribute names"));
        Assert.Contains(problems, x => x.Contains("maxTokenBytes"));
        Assert.Contains(problems, x => x.Contains("cacheSeconds"));
    }

    [Fact]
    public void Only_enabled_models_are_asked_for_entitlements()
    {
        var p = Profile(EntitlementDelivery.Token, "rbac", "abac");
        p.Content = ["roles", "groups", "permissions"];
        Assert.Equal(new[] { "rbac" }, p.EntitlementModels());
    }

    [Fact]
    public void Api_delivery_puts_only_the_mode_in_the_token()
    {
        var set = EntitlementClaims.Build(Profile(EntitlementDelivery.Api, "rbac"), Sample(), "ent:t:user:alice");
        Assert.Equal("api", set.Mode);
        Assert.Equal(new[] { EntitlementClaims.Mode }, set.Claims.Keys);
    }

    [Fact]
    public void Token_delivery_puts_the_entitlements_in_claims()
    {
        var set = EntitlementClaims.Build(Profile(EntitlementDelivery.Token, "rbac", "groups"), Sample(), "ent:t:user:alice");
        Assert.Equal("token", set.Mode);
        Assert.Equal(2, set.Claims[EntitlementClaims.Roles].GetArrayLength());
        Assert.Equal("finance", set.Claims[EntitlementClaims.Groups][0].GetString());
        Assert.Equal("wiki:write", set.Claims[EntitlementClaims.Denied][0].GetString());
        Assert.Equal(7, set.Claims[EntitlementClaims.Revisions].GetProperty("rbac").GetInt64());
        Assert.False(set.NeedsCache);
    }

    [Fact]
    public void Oversized_token_claims_fall_back_to_the_cache_with_an_overage_flag()
    {
        var p = Profile(EntitlementDelivery.Token, "rbac", "groups");
        p.MaxTokenBytes = 256;
        var set = EntitlementClaims.Build(p, Sample(permissions: 200), "ent:t:user:alice");
        Assert.Equal("cache", set.Mode);
        Assert.True(set.Overage);
        Assert.True(set.NeedsCache);
        Assert.Equal("ent:t:user:alice", set.Claims[EntitlementClaims.Context].GetString());
        Assert.False(set.Claims.ContainsKey(EntitlementClaims.Permissions));
    }

    [Fact]
    public void Cache_delivery_puts_only_a_reference_in_the_token()
    {
        var set = EntitlementClaims.Build(Profile(EntitlementDelivery.Cache, "rbac"), Sample(), "ent:t:user:alice");
        Assert.Equal(new[] { EntitlementClaims.Context, EntitlementClaims.Mode, EntitlementClaims.Revisions }, set.Claims.Keys.Order());
    }

    [Fact]
    public void Cached_entitlements_are_stale_after_a_newer_revision_only()
    {
        var e = Sample();
        Assert.False(e.IsStale(new Dictionary<string, long> { ["rbac"] = 7, ["groups"] = 3 }));
        Assert.False(e.IsStale(new Dictionary<string, long>()));            // unknown: not stale
        Assert.True(e.IsStale(new Dictionary<string, long> { ["groups"] = 4 }));
    }

    [Fact]
    public void Merging_unions_the_models_and_lists_groups_only_when_delivered()
    {
        var shares = new[]
        {
            new EngineEntitlementsContracts("groups", 3, Groups: ["finance"], Permissions: ["wiki:read"], DeniedPermissions: ["wiki:write"]),
            new EngineEntitlementsContracts("rbac", 7, Roles: ["editor"], Permissions: ["doc:read", "wiki:read"]),
        };
        var delivered = EntitlementService.Merge("user:a", shares, new HashSet<string> { "groups", "rbac" }, Now);
        Assert.Equal(new[] { "doc:read", "wiki:read" }, delivered.Permissions);
        Assert.Equal(new[] { "finance" }, delivered.Groups);
        Assert.Equal(3, delivered.Revisions["groups"]);

        var hidden = EntitlementService.Merge("user:a", shares, new HashSet<string> { "rbac" }, Now);
        Assert.Empty(hidden.Groups);
    }

    [Fact]
    public void Cache_keys_are_stable() =>
        Assert.Equal("ent:11111111111111111111111111111111:user:alice", CacheKeysContracts.Entitlements(Guid.Parse("11111111-1111-1111-1111-111111111111"), "user:alice"));
}
