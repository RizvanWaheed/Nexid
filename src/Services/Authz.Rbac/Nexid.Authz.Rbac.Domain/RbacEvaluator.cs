using Nexid.Authz.SharedKernel;

namespace Nexid.Authz.Rbac.Domain;

/// <summary>One assignment that applies to the request, with the subject it was granted to.</summary>
public sealed record ActiveRole(string Role, string Via, string Scope);

/// <summary>Outcome of an RBAC evaluation: permit with the granting role and permission, or not applicable.</summary>
public sealed record RbacResult(Effect Effect, string Reason, IReadOnlyList<string> Matched, IReadOnlyList<string> Trace);

/// <summary>
/// Core RBAC (NIST): permit when a role held by the subject — directly or through one of its groups, at a scope that
/// covers the resource, not expired — grants a permission matching <c>resourceType:action</c>. RBAC never denies: an
/// unmatched request is NotApplicable, so other engines (or the default deny) decide.
/// </summary>
public static class RbacEvaluator
{
    public static RbacResult Evaluate(RoleGraph graph, IEnumerable<RoleAssignment> assignments, IReadOnlyCollection<string> subjects,
        string resourceType, string action, string resourceScope, DateTimeOffset now, bool explain = false)
    {
        var trace = explain ? new List<string>() : null;
        var active = ActiveRoles(graph, assignments, subjects, resourceScope, now, trace);
        if (active.Count == 0)
            return new RbacResult(Effect.NotApplicable, $"No role applies at {resourceScope}.", [], trace ?? []);

        foreach (var held in active)
        {
            foreach (var role in graph.Closure(held.Role))
            {
                var permission = graph.Find(role)!.Permissions.FirstOrDefault(p => PermissionPattern.Matches(p, resourceType, action));
                if (permission is null) continue;
                var how = role == held.Role ? $"role:{role}" : $"role:{role} (inherited by {held.Role})";
                trace?.Add($"{how} grants {permission} → permit");
                return new RbacResult(Effect.Permit, $"{how} via {held.Via} at {held.Scope} grants {permission}.",
                    [$"role:{held.Role}", $"permission:{permission}", $"via:{held.Via}", $"scope:{held.Scope}"], trace ?? []);
            }
        }
        return new RbacResult(Effect.NotApplicable,
            $"Roles {string.Join(", ", active.Select(a => a.Role).Distinct())} do not grant {resourceType}:{action}.", [], trace ?? []);
    }

    /// <summary>Assignments of any of <paramref name="subjects"/> that are active and cover the scope, for roles that exist.</summary>
    public static List<ActiveRole> ActiveRoles(RoleGraph graph, IEnumerable<RoleAssignment> assignments, IReadOnlyCollection<string> subjects,
        string resourceScope, DateTimeOffset now, List<string>? trace = null)
    {
        var result = new List<ActiveRole>();
        foreach (var a in assignments)
        {
            if (!subjects.Contains(a.Subject)) continue;
            if (!a.IsActive(now)) { trace?.Add($"{a.Subject} → {a.Role} at {a.Scope}: expired"); continue; }
            if (!ScopeCovers(a.Scope, resourceScope)) { trace?.Add($"{a.Subject} → {a.Role} at {a.Scope}: does not cover {resourceScope}"); continue; }
            if (!graph.Contains(a.Role)) { trace?.Add($"{a.Subject} → {a.Role}: role no longer exists"); continue; }
            trace?.Add($"{a.Subject} → {a.Role} at {a.Scope}: applies");
            result.Add(new ActiveRole(a.Role, a.Subject, a.Scope));
        }
        return result;
    }

    /// <summary>Every permission of the roles that apply (inheritance expanded), for "what can this subject do here".</summary>
    public static IReadOnlyList<string> EffectivePermissions(RoleGraph graph, IEnumerable<RoleAssignment> assignments,
        IReadOnlyCollection<string> subjects, string resourceScope, DateTimeOffset now) =>
        ActiveRoles(graph, assignments, subjects, resourceScope, now)
            .SelectMany(a => graph.Closure(a.Role))
            .Distinct(StringComparer.Ordinal)
            .SelectMany(r => graph.Find(r)!.Permissions)
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .ToList();

    /// <summary>Segment-aware prefix: <c>/org/acme</c> covers <c>/org/acme/x</c> but not <c>/org/acme2</c>.</summary>
    public static bool ScopeCovers(string assignment, string target) =>
        assignment == "/" || target == assignment
        || (target.StartsWith(assignment, StringComparison.Ordinal) && target.Length > assignment.Length && target[assignment.Length] == '/');

    /// <summary>True when two scopes overlap (one covers the other): the case separation of duty cares about.</summary>
    public static bool ScopesOverlap(string a, string b) => ScopeCovers(a, b) || ScopeCovers(b, a);

    /// <summary>
    /// Constraints that would be violated if <paramref name="subject"/> also held <paramref name="role"/> at
    /// <paramref name="scope"/>, given its current assignments (inheritance counts: a role that inherits a constrained role
    /// holds it).
    /// </summary>
    public static IReadOnlyList<string> SodViolations(RoleGraph graph, IEnumerable<SodConstraint> constraints,
        IEnumerable<RoleAssignment> subjectAssignments, string role, string scope, DateTimeOffset now)
    {
        var held = subjectAssignments.Where(a => a.IsActive(now) && ScopesOverlap(a.Scope, scope))
            .SelectMany(a => graph.Closure(a.Role))
            .Concat(graph.Closure(role).DefaultIfEmpty(role))
            .ToHashSet(StringComparer.Ordinal);
        var violations = new List<string>();
        foreach (var c in constraints)
        {
            var count = c.Roles.Count(held.Contains);
            if (count > c.MaxRoles)
                violations.Add($"{c.Name}: at most {c.MaxRoles} of [{string.Join(", ", c.Roles)}] (would hold {count})");
        }
        return violations;
    }
}
