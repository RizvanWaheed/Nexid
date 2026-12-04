namespace Nexid.Authz.Rebac.Domain;

/// <summary>Semantic checks: every reference resolves, arrows walk relations, and no permission is defined in terms of itself without an arrow.</summary>
internal static class SchemaValidator
{
    public static void Validate(Schema schema)
    {
        foreach (var type in schema.Types.Values)
        {
            foreach (var relation in type.Relations.Values)
            foreach (var allowed in relation.Allowed)
            {
                var target = schema.Find(allowed.Type) ?? throw Error($"{type.Name}#{relation.Name}: unknown type '{allowed.Type}'.");
                if (allowed.Relation is { } r && !target.Has(r)) throw Error($"{type.Name}#{relation.Name}: '{allowed.Type}' has no relation or permission '{r}'.");
            }
            foreach (var permission in type.Permissions.Values) Check(schema, type, permission.Name, permission.Expression);
            DetectCycles(type);
        }
    }

    private static void Check(Schema schema, TypeDefinition type, string permission, Rewrite rewrite)
    {
        switch (rewrite)
        {
            case UnionRewrite u: foreach (var c in u.Children) Check(schema, type, permission, c); break;
            case IntersectionRewrite i: foreach (var c in i.Children) Check(schema, type, permission, c); break;
            case ExclusionRewrite e: Check(schema, type, permission, e.Base); Check(schema, type, permission, e.Subtract); break;
            case ComputedRewrite c when !type.Has(c.Name):
                throw Error($"{type.Name}#{permission}: '{c.Name}' is not a relation or permission of '{type.Name}'.");
            case ArrowRewrite a:
                if (!type.Relations.TryGetValue(a.Tupleset, out var tupleset))
                    throw Error($"{type.Name}#{permission}: '{a.Tupleset}' in '{a}' must be a relation of '{type.Name}' (arrows walk relations, not permissions).");
                var targets = tupleset.Allowed.Where(x => !x.Wildcard && x.Relation is null).Select(x => schema.Find(x.Type)!).ToList();
                if (targets.Count == 0)
                    throw Error($"{type.Name}#{permission}: '{a.Tupleset}' only allows wildcards or usersets; an arrow needs plain object types.");
                if (!targets.Any(t => t.Has(a.Computed)))
                    throw Error($"{type.Name}#{permission}: none of [{string.Join(", ", targets.Select(t => t.Name))}] has '{a.Computed}'.");
                break;
        }
    }

    /// <summary>Permissions referring to each other on the same object (not through arrows) must not loop.</summary>
    private static void DetectCycles(TypeDefinition type)
    {
        var state = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var p in type.Permissions.Keys) Visit(p, []);

        void Visit(string name, List<string> path)
        {
            if (!type.Permissions.TryGetValue(name, out var permission)) return; // relations end the walk
            if (state.TryGetValue(name, out var s))
            {
                if (s == 1) throw Error($"{type.Name}: permission cycle {string.Join(" → ", path.SkipWhile(x => x != name).Append(name))}.");
                return;
            }
            state[name] = 1;
            path.Add(name);
            foreach (var next in Computed(permission.Expression)) Visit(next, path);
            path.RemoveAt(path.Count - 1);
            state[name] = 2;
        }
    }

    private static IEnumerable<string> Computed(Rewrite r) => r switch
    {
        UnionRewrite u => u.Children.SelectMany(Computed),
        IntersectionRewrite i => i.Children.SelectMany(Computed),
        ExclusionRewrite e => Computed(e.Base).Concat(Computed(e.Subtract)),
        ComputedRewrite c => [c.Name],
        _ => [],
    };

    private static SchemaException Error(string message) => new(message, 0, 0);
}
