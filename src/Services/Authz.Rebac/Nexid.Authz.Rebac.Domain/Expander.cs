namespace Nexid.Authz.Rebac.Domain;

/// <summary>One node of an expansion tree (Zanzibar Expand): who is in <c>object#name</c>, one level deep.</summary>
public sealed record ExpandNode(string Kind, string Of, IReadOnlyList<ExpandNode>? Children = null, IReadOnlyList<string>? Subjects = null);

/// <summary>
/// Expands a relation or permission into a tree: operators become nodes, relations become leaves listing their
/// subjects (usersets are listed as <c>group:finance#member</c>, not expanded further), arrows list the walked objects.
/// </summary>
public sealed class Expander(Schema schema, ITupleReader reader, int maxDepth = 8)
{
    public async Task<ExpandNode> ExpandAsync(string objectType, string objectId, string name, CancellationToken ct) =>
        await ExpandAsync(objectType, objectId, name, 0, ct);

    private async Task<ExpandNode> ExpandAsync(string objectType, string objectId, string name, int depth, CancellationToken ct)
    {
        var of = $"{objectType}:{objectId}#{name}";
        var type = schema.Find(objectType);
        if (type is null) return new ExpandNode("unknown", of);
        if (type.Relations.ContainsKey(name))
        {
            var tuples = await reader.ReadAsync(objectType, objectId, name, ct);
            return new ExpandNode("relation", of, Subjects: tuples.Select(t => t.SubjectRelation is null ? $"{t.SubjectType}:{t.SubjectId}" : $"{t.SubjectType}:{t.SubjectId}#{t.SubjectRelation}").ToList());
        }
        if (type.Permissions.TryGetValue(name, out var permission))
            return depth >= maxDepth ? new ExpandNode("truncated", of) : await RewriteAsync(objectType, objectId, of, permission.Expression, depth, ct);
        return new ExpandNode("none", of);
    }

    private async Task<ExpandNode> RewriteAsync(string objectType, string objectId, string of, Rewrite rewrite, int depth, CancellationToken ct)
    {
        switch (rewrite)
        {
            case NilRewrite: return new ExpandNode("nil", of);
            case ComputedRewrite c: return await ExpandAsync(objectType, objectId, c.Name, depth + 1, ct);
            case UnionRewrite u: return new ExpandNode("union", of, await ChildrenAsync(u.Children));
            case IntersectionRewrite i: return new ExpandNode("intersection", of, await ChildrenAsync(i.Children));
            case ExclusionRewrite e: return new ExpandNode("exclusion", of, await ChildrenAsync([e.Base, e.Subtract]));
            case ArrowRewrite a:
                var nodes = new List<ExpandNode>();
                foreach (var t in await reader.ReadAsync(objectType, objectId, a.Tupleset, ct))
                    if (t.SubjectRelation is null && t.SubjectId != TupleKey.Wildcard)
                        nodes.Add(await ExpandAsync(t.SubjectType, t.SubjectId, a.Computed, depth + 1, ct));
                return new ExpandNode("arrow", $"{of} ({a})", nodes);
            default: throw new InvalidOperationException();
        }

        async Task<IReadOnlyList<ExpandNode>> ChildrenAsync(IEnumerable<Rewrite> children)
        {
            var list = new List<ExpandNode>();
            foreach (var child in children) list.Add(await RewriteAsync(objectType, objectId, of, child, depth, ct));
            return list;
        }
    }
}
