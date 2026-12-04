using Nexid.Authz.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Authz.Rebac.Domain;

/// <summary>Write-time validation of tuples against the schema.</summary>
public static class TupleRules
{
    /// <summary>Null when the tuple fits the schema; otherwise why not.</summary>
    public static string? Problem(Schema schema, TupleKey t)
    {
        var type = schema.Find(t.ObjectType);
        if (type is null) return $"unknown type '{t.ObjectType}'";
        if (!type.Relations.TryGetValue(t.Relation, out var relation))
            return type.Permissions.ContainsKey(t.Relation)
                ? $"'{t.ObjectType}#{t.Relation}' is a permission (computed); write tuples for relations"
                : $"'{t.ObjectType}' has no relation '{t.Relation}'";
        var fits = relation.Allowed.Any(a => a.Type == t.SubjectType && (t.SubjectId == TupleKey.Wildcard
            ? a.Wildcard
            : !a.Wildcard && a.Relation == t.SubjectRelation));
        return fits ? null : $"'{t.ObjectType}#{t.Relation}' accepts {string.Join(" | ", relation.Allowed)}, not {Subject(t)}";
    }

    public static void Ensure(Schema schema, TupleKey t)
    {
        if (Problem(schema, t) is { } problem) throw new DomainValidationExceptionDomain($"{t}: {problem}.");
    }

    private static string Subject(TupleKey t) => t.SubjectId == TupleKey.Wildcard ? $"{t.SubjectType}:*"
        : t.SubjectRelation is null ? t.SubjectType : $"{t.SubjectType}#{t.SubjectRelation}";
}
