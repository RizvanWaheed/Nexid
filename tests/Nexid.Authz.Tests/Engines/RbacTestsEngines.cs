using Nexid.Authz.Rbac.Domain;
using Nexid.Authz.SharedKernel;

namespace Nexid.Authz.Tests.Engines;

public sealed class RbacTestsEngines
{
    private static readonly DateTimeOffset Now = new(2026, 11, 30, 10, 0, 0, TimeSpan.Zero);

    private static Role R(string name, string[] permissions, params string[] inherits) =>
        new() { Name = name, Permissions = [.. permissions], Inherits = [.. inherits] };

    private static RoleAssignment A(string subject, string role, string scope = "/", DateTimeOffset? expires = null) =>
        new() { Subject = subject, Role = role, Scope = scope, ExpiresAt = expires, CreatedBy = "test" };

    private static readonly RoleGraph Graph = new([
        R("viewer", ["document:read"]),
        R("editor", ["document:write"], "viewer"),
        R("admin", ["*:*"], "editor"),
    ], 1);

    [Fact]
    public void Inherited_permission_permits()
    {
        var r = RbacEvaluator.Evaluate(Graph, [A("user:alice", "editor")], ["user:alice"], "document", "read", "/", Now);
        Assert.Equal(Effect.Permit, r.Effect);
        Assert.Contains("role:editor", r.Matched);
    }

    [Fact]
    public void Scope_must_cover_the_resource()
    {
        var assignments = new[] { A("user:alice", "editor", "/org/acme/sales") };
        Assert.Equal(Effect.Permit, RbacEvaluator.Evaluate(Graph, assignments, ["user:alice"], "document", "write", "/org/acme/sales/q3", Now).Effect);
        Assert.Equal(Effect.NotApplicable, RbacEvaluator.Evaluate(Graph, assignments, ["user:alice"], "document", "write", "/org/acme/finance", Now).Effect);
        // Prefix of a segment is not coverage.
        Assert.Equal(Effect.NotApplicable, RbacEvaluator.Evaluate(Graph, assignments, ["user:alice"], "document", "write", "/org/acme/salesforce", Now).Effect);
    }

    [Fact]
    public void Expired_assignments_do_not_apply() =>
        Assert.Equal(Effect.NotApplicable,
            RbacEvaluator.Evaluate(Graph, [A("user:alice", "admin", expires: Now.AddMinutes(-1))], ["user:alice"], "invoice", "approve", "/", Now).Effect);

    [Fact]
    public void Group_assignments_apply_through_the_subject_set() =>
        Assert.Equal(Effect.Permit,
            RbacEvaluator.Evaluate(Graph, [A("group:finance", "viewer")], ["user:bob", "group:finance"], "document", "read", "/", Now).Effect);

    [Fact]
    public void Rbac_never_denies_it_only_permits_or_abstains() =>
        Assert.Equal(Effect.NotApplicable, RbacEvaluator.Evaluate(Graph, [A("user:alice", "viewer")], ["user:alice"], "document", "delete", "/", Now).Effect);

    [Theory]
    [InlineData("document:read", "document", "read", true)]
    [InlineData("document:*", "document", "delete", true)]
    [InlineData("*:read", "invoice", "read", true)]
    [InlineData("document:read", "invoice", "read", false)]
    public void Permission_patterns(string pattern, string type, string action, bool expected) =>
        Assert.Equal(expected, PermissionPattern.Matches(pattern, type, action));

    [Fact]
    public void Inheritance_cycles_are_rejected() =>
        Assert.ThrowsAny<Exception>(() => RoleGraph.EnsureAcyclic([R("viewer", [], "editor"), R("editor", [])], "editor", ["viewer"]));
}
