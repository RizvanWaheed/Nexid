namespace Nexid.Authz.Rebac.Domain;

/// <summary>
/// A compiled authorization model (Zanzibar namespace configuration): object types, the relations tuples can be written
/// for, and permissions computed from relations with union (<c>+</c>), intersection (<c>&amp;</c>), exclusion
/// (<c>-</c>) and arrows (<c>parent-&gt;view</c>, Zanzibar tuple-to-userset).
/// </summary>
public sealed class Schema
{
    public Schema(IReadOnlyDictionary<string, TypeDefinition> types, string source)
    {
        Types = types;
        Source = source;
    }

    public IReadOnlyDictionary<string, TypeDefinition> Types { get; }
    public string Source { get; }

    public TypeDefinition? Find(string type) => Types.GetValueOrDefault(type);

    public static readonly Schema Empty = new(new Dictionary<string, TypeDefinition>(StringComparer.Ordinal), "");
}

public sealed class TypeDefinition(string name, IReadOnlyDictionary<string, RelationDefinition> relations, IReadOnlyDictionary<string, PermissionDefinition> permissions)
{
    public string Name { get; } = name;
    public IReadOnlyDictionary<string, RelationDefinition> Relations { get; } = relations;
    public IReadOnlyDictionary<string, PermissionDefinition> Permissions { get; } = permissions;

    public bool Has(string relationOrPermission) => Relations.ContainsKey(relationOrPermission) || Permissions.ContainsKey(relationOrPermission);
}

/// <summary>
/// A relation tuples are written for, with the subject types it accepts: <c>user</c>, <c>user:*</c> (everyone of that
/// type), <c>group#member</c> (every member of a group).
/// </summary>
public sealed record RelationDefinition(string Name, IReadOnlyList<AllowedSubject> Allowed);

public sealed record AllowedSubject(string Type, string? Relation = null, bool Wildcard = false)
{
    public override string ToString() => Wildcard ? $"{Type}:*" : Relation is null ? Type : $"{Type}#{Relation}";
}

public sealed record PermissionDefinition(string Name, Rewrite Expression);

/// <summary>Permission expression tree.</summary>
public abstract record Rewrite;

public sealed record UnionRewrite(IReadOnlyList<Rewrite> Children) : Rewrite
{
    public override string ToString() => "(" + string.Join(" + ", Children) + ")";
}

public sealed record IntersectionRewrite(IReadOnlyList<Rewrite> Children) : Rewrite
{
    public override string ToString() => "(" + string.Join(" & ", Children) + ")";
}

public sealed record ExclusionRewrite(Rewrite Base, Rewrite Subtract) : Rewrite
{
    public override string ToString() => $"({Base} - {Subtract})";
}

/// <summary>Another relation or permission of the same object.</summary>
public sealed record ComputedRewrite(string Name) : Rewrite
{
    public override string ToString() => Name;
}

/// <summary><c>tupleset-&gt;computed</c>: for each object related through <see cref="Tupleset"/>, its <see cref="Computed"/>.</summary>
public sealed record ArrowRewrite(string Tupleset, string Computed) : Rewrite
{
    public override string ToString() => $"{Tupleset}->{Computed}";
}

/// <summary>The empty set (<c>nil</c>), e.g. to disable a permission.</summary>
public sealed record NilRewrite : Rewrite
{
    public override string ToString() => "nil";
}
