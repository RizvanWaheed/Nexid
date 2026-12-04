using Nexid.Authz.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Authz.Rebac.Domain;

/// <summary>
/// A relationship (Zanzibar relation tuple) <c>object#relation@subject</c>, e.g. <c>document:q3#viewer@user:alice</c>,
/// <c>document:q3#viewer@group:finance#member</c> or <c>document:q3#viewer@user:*</c>. Rows are versioned: a delete sets
/// <see cref="DeletedRevision"/>, so reads at an older revision still see the tuple (snapshot reads and change history).
/// </summary>
public sealed class RelationTuple : ITenantOwnedDomain
{
    public long Id { get; set; }
    public Guid TenantId { get; set; }
    public required string ObjectType { get; set; }
    public required string ObjectId { get; set; }
    public required string Relation { get; set; }
    public required string SubjectType { get; set; }
    /// <summary>Subject id, or <c>*</c> for every subject of the type.</summary>
    public required string SubjectId { get; set; }
    /// <summary>Empty for a plain subject; the relation for a userset subject (<c>group:finance#member</c>).</summary>
    public string SubjectRelation { get; set; } = "";
    /// <summary>Optional end of the relationship (time-bound access).</summary>
    public DateTimeOffset? ExpiresAt { get; set; }
    public long CreatedRevision { get; set; }
    public long? DeletedRevision { get; set; }
    /// <summary>True until deleted; backs the "one live tuple per key" unique index on every engine.</summary>
    public bool Live { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
    public required string CreatedBy { get; set; }

    public TupleKey Key => new(ObjectType, ObjectId, Relation, SubjectType, SubjectId, SubjectRelation.Length == 0 ? null : SubjectRelation);

    public bool LiveAt(long revision, DateTimeOffset now) =>
        CreatedRevision <= revision && (DeletedRevision is null || DeletedRevision > revision) && (ExpiresAt is null || ExpiresAt > now);
}

/// <summary>Identity of a tuple, in Zanzibar text form <c>type:id#relation@type:id[#relation]</c>.</summary>
public sealed record TupleKey(string ObjectType, string ObjectId, string Relation, string SubjectType, string SubjectId, string? SubjectRelation = null)
{
    public const string Wildcard = "*";

    public override string ToString() =>
        $"{ObjectType}:{ObjectId}#{Relation}@{SubjectType}:{SubjectId}" + (SubjectRelation is null ? "" : $"#{SubjectRelation}");

    public static TupleKey Parse(string text)
    {
        var at = text.IndexOf('@');
        if (at <= 0) throw Invalid(text);
        var (objectPart, subjectPart) = (text[..at], text[(at + 1)..]);
        var hash = objectPart.LastIndexOf('#');
        if (hash <= 0) throw Invalid(text);
        var obj = Object(objectPart[..hash], text);
        var relation = objectPart[(hash + 1)..];
        string? subjectRelation = null;
        var subjectHash = subjectPart.IndexOf('#');
        if (subjectHash >= 0)
        {
            subjectRelation = subjectPart[(subjectHash + 1)..];
            subjectPart = subjectPart[..subjectHash];
        }
        var subject = Object(subjectPart, text, allowWildcard: true);
        var key = new TupleKey(obj.Type, obj.Id, relation, subject.Type, subject.Id, subjectRelation);
        key.Validate();
        return key;
    }

    /// <summary>Object and subject ids of tuples are limited to 200 characters (index size on every engine).</summary>
    public const int MaxIdLength = 200;

    public void Validate()
    {
        if (ObjectId.Length > MaxIdLength || SubjectId.Length > MaxIdLength) throw Invalid(ToString(), $"id longer than {MaxIdLength} characters");
        if (!Identifiers.IsType(ObjectType) || !Identifiers.IsId(ObjectId) || ObjectId == Wildcard) throw Invalid(ToString(), "object");
        if (!Identifiers.IsType(Relation)) throw Invalid(ToString(), "relation");
        if (!Identifiers.IsType(SubjectType) || !Identifiers.IsId(SubjectId)) throw Invalid(ToString(), "subject");
        if (SubjectRelation is not null && (!Identifiers.IsType(SubjectRelation) || SubjectId == Wildcard)) throw Invalid(ToString(), "subject relation");
    }

    private static (string Type, string Id) Object(string text, string whole, bool allowWildcard = false)
    {
        var colon = text.IndexOf(':');
        if (colon <= 0 || colon == text.Length - 1) throw Invalid(whole);
        var id = text[(colon + 1)..];
        if (id == Wildcard && !allowWildcard) throw Invalid(whole);
        return (text[..colon], id);
    }

    private static DomainValidationExceptionDomain Invalid(string text, string? part = null) =>
        new($"'{text}' is not a relationship of the form type:id#relation@type:id[#relation]" + (part is null ? "." : $" (invalid {part})."));
}
