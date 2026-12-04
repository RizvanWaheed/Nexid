using Nexid.Authz.Contracts;
using Nexid.Authz.Rebac.Domain;

namespace Nexid.Authz.Rebac.Application.Contracts;

public sealed record SchemaInputContracts(string Schema);

public sealed record SchemaViewContracts(int Version, string Schema, long Revision, string CreatedBy, DateTimeOffset CreatedAt,
    IReadOnlyList<SchemaTypeViewContracts> Types);

public sealed record SchemaTypeViewContracts(string Name, IReadOnlyList<string> Relations, IReadOnlyList<string> Permissions);

public sealed record SchemaVersionViewContracts(int Version, long Revision, string CreatedBy, DateTimeOffset CreatedAt);

public sealed record SchemaValidationContracts(bool Valid, string? Error, int? Line, int? Column, IReadOnlyList<SchemaTypeViewContracts>? Types,
    IReadOnlyList<string>? IncompatibleTuples);

/// <summary><c>touch</c> (create or refresh), <c>create</c> (fail if present) or <c>delete</c> (no-op if absent).</summary>
public sealed record TupleWriteContracts(string Operation, string Tuple, DateTimeOffset? ExpiresAt = null);

/// <summary>A tuple filter; <see cref="ObjectType"/> is required, every other field narrows it.</summary>
public sealed record TupleFilterContracts(string ObjectType, string? ObjectId = null, string? Relation = null, string? SubjectType = null,
    string? SubjectId = null, string? SubjectRelation = null);

/// <summary><c>must_exist</c> or <c>must_not_exist</c> a live tuple matching the filter, checked inside the write transaction.</summary>
public sealed record PreconditionContracts(string Operation, TupleFilterContracts Filter);

public sealed record WriteTuplesInputContracts(IReadOnlyList<TupleWriteContracts> Writes, IReadOnlyList<PreconditionContracts>? Preconditions = null);

public sealed record DeleteTuplesInputContracts(TupleFilterContracts Filter, IReadOnlyList<PreconditionContracts>? Preconditions = null);

public sealed record DeleteResultContracts(int Deleted, long Revision);

public sealed record TupleViewContracts(string Tuple, DateTimeOffset? ExpiresAt, long CreatedRevision, string CreatedBy, DateTimeOffset CreatedAt);

public sealed record TupleChangeViewContracts(long Revision, string Operation, string Tuple, DateTimeOffset At);

/// <summary>Native check: <c>{"resource":"document:q3","permission":"view","subject":"user:alice"}</c>; subject may be a userset (<c>group:fin#member</c>).</summary>
public sealed record RebacCheckRequestContracts(string Resource, string Permission, string Subject, ConsistencyContracts? Consistency = null,
    IReadOnlyList<string>? ContextualTuples = null, bool Explain = false);

public sealed record RebacCheckResponseContracts(bool Allowed, IReadOnlyList<string> Path, long Revision, IReadOnlyList<string>? Trace, int Lookups);

public sealed record ExpandRequestContracts(string Resource, string Permission, ConsistencyContracts? Consistency = null);

public sealed record ExpandResponseContracts(ExpandNode Tree, long Revision);

public sealed record LookupResourcesRequestContracts(string ResourceType, string Permission, string Subject, ConsistencyContracts? Consistency = null, string? Cursor = null, int Limit = 100);

public sealed record LookupSubjectsRequestContracts(string Resource, string Permission, string SubjectType, ConsistencyContracts? Consistency = null, string? Cursor = null, int Limit = 100);

public sealed record LookupResponseContracts(IReadOnlyList<string> Results, string? NextCursor, long Revision, bool Truncated);
