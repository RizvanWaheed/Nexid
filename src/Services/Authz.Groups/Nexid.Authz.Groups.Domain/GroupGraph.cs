using Nexid.Authz.Expressions;
using Nexid.Authz.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Authz.Groups.Domain;

/// <summary>A group a subject belongs to and one path explaining why (<c>user:7 → emea-sales → sales</c>).</summary>
public sealed record GroupPath(string Group, IReadOnlyList<string> Path, bool Dynamic);

public sealed record GroupsResult(Effect Effect, string Reason, IReadOnlyList<string> Matched, IReadOnlyList<string> Trace);

/// <summary>
/// Compiled view of a tenant's groups: definitions, compiled dynamic rules, group-in-group edges and grants. User
/// memberships are not part of it (there can be millions); they are loaded per subject.
/// </summary>
public sealed class GroupGraph
{
    public const int MaxDepth = 32;
    public static readonly IReadOnlyList<string> RuleVariables = ["subject"];

    private readonly Dictionary<string, Group> _groups;
    private readonly Dictionary<string, CompiledExpression> _rules = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<Membership>> _parentsOfGroup;
    private readonly Dictionary<string, List<GroupGrant>> _grants;

    public GroupGraph(IEnumerable<Group> groups, IEnumerable<Membership> groupEdges, IEnumerable<GroupGrant> grants, long revision)
    {
        Revision = revision;
        _groups = groups.ToDictionary(g => g.Name, StringComparer.Ordinal);
        foreach (var g in _groups.Values.Where(g => g.Kind == GroupKind.Dynamic && !string.IsNullOrWhiteSpace(g.Rule)))
            if (ExpressionCompiler.TryCompile(g.Rule!, RuleVariables, out var compiled, out _)) _rules[g.Name] = compiled!;
        _parentsOfGroup = groupEdges.Where(m => m.Member.StartsWith("group:", StringComparison.Ordinal))
            .GroupBy(m => m.Member[6..], StringComparer.Ordinal).ToDictionary(x => x.Key, x => x.ToList(), StringComparer.Ordinal);
        _grants = grants.GroupBy(g => g.Group, StringComparer.Ordinal).ToDictionary(x => x.Key, x => x.ToList(), StringComparer.Ordinal);
    }

    public long Revision { get; }
    public IReadOnlyCollection<Group> Groups => _groups.Values;
    public Group? Find(string name) => _groups.GetValueOrDefault(name);
    public IReadOnlyList<GroupGrant> GrantsOf(string group) => _grants.GetValueOrDefault(group) ?? [];
    public bool HasDynamicGroups => _rules.Count > 0;
    public bool DynamicRulesRead(string attribute) => _rules.Values.Any(r => r.ReadsAny(attribute));

    /// <summary>
    /// Every group the subject belongs to: its direct memberships, the dynamic groups whose rule its attributes satisfy,
    /// and, transitively, the groups those groups belong to. Expired edges are skipped; cycles and depth are bounded.
    /// </summary>
    public IReadOnlyList<GroupPath> Closure(string subject, IEnumerable<Membership> directMemberships,
        IReadOnlyDictionary<string, object?> attributes, DateTimeOffset now, IReadOnlyCollection<string>? claimedGroups = null, List<string>? trace = null)
    {
        var result = new Dictionary<string, GroupPath>(StringComparer.Ordinal);
        var queue = new Queue<GroupPath>();

        void Enqueue(string group, IReadOnlyList<string> path, bool dynamic)
        {
            if (!_groups.ContainsKey(group) || result.ContainsKey(group)) return;
            var p = new GroupPath(group, path, dynamic);
            result[group] = p;
            queue.Enqueue(p);
        }

        foreach (var m in directMemberships.Where(m => m.Member == subject))
        {
            if (m.IsActive(now)) Enqueue(m.Group, [subject, m.Group], false);
            else trace?.Add($"{subject} → {m.Group}: membership expired");
        }
        foreach (var claimed in claimedGroups ?? [])
            Enqueue(claimed, [subject, $"{claimed} (claimed in token)"], false);

        if (_rules.Count > 0)
        {
            var context = new EvaluationContext(new Dictionary<string, object?>(StringComparer.Ordinal) { ["subject"] = attributes }, now);
            foreach (var (name, rule) in _rules)
            {
                try
                {
                    if (rule.IsTrue(context)) Enqueue(name, [subject, $"{name} (rule)"], true);
                }
                catch (EvaluationException ex)
                {
                    trace?.Add($"dynamic group {name}: {ex.Message} → not a member");
                }
            }
        }

        while (queue.TryDequeue(out var current))
        {
            if (current.Path.Count > MaxDepth) { trace?.Add($"{current.Group}: nesting deeper than {MaxDepth}, stopped"); continue; }
            foreach (var edge in _parentsOfGroup.GetValueOrDefault(current.Group) ?? [])
            {
                if (!edge.IsActive(now)) continue;
                Enqueue(edge.Group, [.. current.Path, edge.Group], current.Dynamic);
            }
        }
        return result.Values.OrderBy(p => p.Path.Count).ThenBy(p => p.Group, StringComparer.Ordinal).ToList();
    }

    /// <summary>Deny grants override permit grants; no matching grant is NotApplicable.</summary>
    public GroupsResult Evaluate(IReadOnlyList<GroupPath> groups, string resourceType, string action, string resourceScope, DateTimeOffset now,
        List<string>? trace = null)
    {
        GroupGrant? permit = null;
        GroupPath? permitVia = null;
        foreach (var membership in groups)
        {
            foreach (var g in _grants.GetValueOrDefault(membership.Group) ?? [])
            {
                if (!g.IsActive(now) || !ScopeCovers(g.Scope, resourceScope) || !PermissionMatches(g.Permission, resourceType, action)) continue;
                trace?.Add($"{string.Join(" → ", membership.Path)}: {g.Effect} {g.Permission} at {g.Scope}");
                if (g.Effect == Effect.Deny)
                    return new GroupsResult(Effect.Deny, $"group:{membership.Group} is denied {g.Permission} at {g.Scope}.",
                        [$"group:{membership.Group}", $"grant:{g.Id}", $"deny:{g.Permission}"], trace ?? []);
                if (permit is null) (permit, permitVia) = (g, membership);
            }
        }
        if (permit is not null)
            return new GroupsResult(Effect.Permit, $"group:{permitVia!.Group} ({string.Join(" → ", permitVia.Path)}) is granted {permit.Permission} at {permit.Scope}.",
                [$"group:{permitVia.Group}", $"grant:{permit.Id}", $"permission:{permit.Permission}"], trace ?? []);
        return new GroupsResult(Effect.NotApplicable,
            groups.Count == 0 ? "The subject is in no group." : $"No grant of groups {string.Join(", ", groups.Take(10).Select(g => g.Group))} matches {resourceType}:{action}.",
            [], trace ?? []);
    }

    /// <summary>Throws when making <paramref name="child"/> a member of <paramref name="parent"/> would create a cycle.</summary>
    public void EnsureNoCycle(string parent, string child)
    {
        if (parent == child) throw new DomainValidationExceptionDomain("A group cannot contain itself.");
        // A cycle exists if parent is already (transitively) inside child.
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var stack = new Stack<string>();
        stack.Push(parent);
        while (stack.TryPop(out var g))
        {
            if (!seen.Add(g)) continue;
            if (g == child) throw new DomainValidationExceptionDomain($"group:{child} already contains group:{parent} (directly or through nesting).");
            foreach (var edge in _parentsOfGroup.GetValueOrDefault(g) ?? []) stack.Push(edge.Group);
        }
    }

    public static bool ScopeCovers(string assignment, string target) =>
        assignment == "/" || target == assignment
        || (target.StartsWith(assignment, StringComparison.Ordinal) && target.Length > assignment.Length && target[assignment.Length] == '/');

    public static bool PermissionMatches(string pattern, string resourceType, string action)
    {
        var colon = pattern.IndexOf(':');
        if (colon <= 0) return false;
        var type = pattern[..colon];
        var act = pattern[(colon + 1)..];
        return (type == "*" || type == resourceType) && (act == "*" || act == action);
    }
}
