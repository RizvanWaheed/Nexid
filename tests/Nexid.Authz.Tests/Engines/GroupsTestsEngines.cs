using System.Text.Json;
using Nexid.Authz.Expressions;
using Nexid.Authz.Groups.Domain;
using Nexid.Authz.SharedKernel;

namespace Nexid.Authz.Tests.Engines;

public sealed class GroupsTestsEngines
{
    private static readonly DateTimeOffset Now = new(2026, 11, 30, 10, 0, 0, TimeSpan.Zero);

    private static Group G(string name, string? rule = null) =>
        new() { Name = name, Kind = rule is null ? GroupKind.Static : GroupKind.Dynamic, Rule = rule };

    private static Membership M(string group, string member) => new() { Group = group, Member = member, AddedBy = "test" };

    private static GroupGrant Grant(string group, string permission, Effect effect = Effect.Permit, string scope = "/") =>
        new() { Group = group, Permission = permission, Effect = effect, Scope = scope, CreatedBy = "test" };

    private static IReadOnlyDictionary<string, object?> Attributes(string json)
    {
        using var doc = JsonDocument.Parse(json);
        return (IReadOnlyDictionary<string, object?>)Values.FromJson(doc.RootElement)!;
    }

    [Fact]
    public void Nested_groups_are_transitive_and_deny_overrides_permit()
    {
        var edges = new[] { M("staff", "group:finance") };
        var graph = new GroupGraph([G("finance"), G("staff"), G("contractors")], edges,
            [Grant("staff", "wiki:read"), Grant("contractors", "wiki:read", Effect.Deny)], 1);

        var bob = graph.Closure("user:bob", [M("finance", "user:bob")], Attributes("{}"), Now);
        Assert.Equal(new[] { "finance", "staff" }, bob.Select(g => g.Group).Order());
        Assert.Equal(Effect.Permit, graph.Evaluate(bob, "wiki", "read", "/", Now).Effect);

        var eve = graph.Closure("user:eve", [M("finance", "user:eve"), M("contractors", "user:eve")], Attributes("{}"), Now);
        Assert.Equal(Effect.Deny, graph.Evaluate(eve, "wiki", "read", "/", Now).Effect);
    }

    [Fact]
    public void Dynamic_groups_follow_their_rule_and_a_missing_attribute_means_not_a_member()
    {
        var graph = new GroupGraph([G("emea_sales", "subject.region == 'emea' && subject.department == 'sales'")], [], [Grant("emea_sales", "lead:read")], 1);
        Assert.Single(graph.Closure("user:a", [], Attributes("""{"region":"emea","department":"sales"}"""), Now));
        Assert.Empty(graph.Closure("user:b", [], Attributes("""{"region":"emea"}"""), Now));
    }

    [Fact]
    public void Cycles_are_rejected()
    {
        var graph = new GroupGraph([G("a"), G("b")], [M("b", "group:a")], [], 1);
        Assert.ThrowsAny<Exception>(() => graph.EnsureNoCycle("a", "b"));
    }
}
