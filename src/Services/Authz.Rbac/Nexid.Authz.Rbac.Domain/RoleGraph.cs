using Nexid.Authz.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Authz.Rbac.Domain;

/// <summary>
/// Immutable, compiled view of a tenant's roles: inheritance closure precomputed, cycles rejected. Built once per
/// tenant revision and cached; evaluation never touches the database for roles.
/// </summary>
public sealed class RoleGraph
{
    private readonly Dictionary<string, Role> _roles;
    private readonly Dictionary<string, IReadOnlyList<string>> _closure;

    public RoleGraph(IEnumerable<Role> roles, long revision)
    {
        Revision = revision;
        _roles = roles.ToDictionary(r => r.Name, StringComparer.Ordinal);
        _closure = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
        foreach (var name in _roles.Keys) _closure[name] = Expand(name);
    }

    public long Revision { get; }

    public bool Contains(string role) => _roles.ContainsKey(role);

    public Role? Find(string role) => _roles.GetValueOrDefault(role);

    public IReadOnlyCollection<Role> Roles => _roles.Values;

    /// <summary>The role and every role it inherits, transitively (unknown names are ignored).</summary>
    public IReadOnlyList<string> Closure(string role) => _closure.GetValueOrDefault(role) ?? [];

    /// <summary>Throws when <paramref name="role"/> with <paramref name="inherits"/> would create an inheritance cycle.</summary>
    public static void EnsureAcyclic(IEnumerable<Role> existing, string role, IReadOnlyList<string> inherits)
    {
        var graph = existing.Where(r => r.Name != role).ToDictionary(r => r.Name, r => (IReadOnlyList<string>)r.Inherits, StringComparer.Ordinal);
        graph[role] = inherits;
        var state = new Dictionary<string, int>(StringComparer.Ordinal); // 1 = on stack, 2 = done
        foreach (var name in graph.Keys) Visit(name, []);

        void Visit(string name, List<string> path)
        {
            if (state.TryGetValue(name, out var s))
            {
                if (s == 1) throw new DomainValidationExceptionDomain($"Role inheritance cycle: {string.Join(" → ", path.SkipWhile(p => p != name).Append(name))}.");
                return;
            }
            state[name] = 1;
            path.Add(name);
            foreach (var parent in graph.GetValueOrDefault(name) ?? []) Visit(parent, path);
            path.RemoveAt(path.Count - 1);
            state[name] = 2;
        }
    }

    private List<string> Expand(string root)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var order = new List<string>();
        var stack = new Stack<string>();
        stack.Push(root);
        while (stack.TryPop(out var name))
        {
            if (!seen.Add(name) || !_roles.TryGetValue(name, out var role)) continue;
            order.Add(name);
            foreach (var parent in role.Inherits) stack.Push(parent);
        }
        return order;
    }
}
