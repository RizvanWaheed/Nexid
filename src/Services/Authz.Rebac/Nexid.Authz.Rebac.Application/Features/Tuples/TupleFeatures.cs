using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Persistence;
using Nexid.Authz.Security;
using Nexid.Authz.Rebac.Application.Abstractions;
using Nexid.Authz.Rebac.Application.Contracts;
using Nexid.Authz.Rebac.Domain;
using Nexid.Authz.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Authz.Rebac.Application.Features.Tuples;

/// <summary>POST <c>/v1/rebac/tuples</c>: Write and delete relationships atomically, with optional preconditions.</summary>
public sealed record WriteTuplesCommandTuples(WriteTuplesInputContracts Input) : ICommandCqrs<WriteResultContracts>;

/// <summary>POST <c>/v1/rebac/tuples/delete</c>: Delete every live relationship matching a filter.</summary>
public sealed record DeleteTuplesCommandTuples(DeleteTuplesInputContracts Input) : ICommandCqrs<DeleteResultContracts>;

/// <summary>GET <c>/v1/rebac/tuples?objectType=&amp;objectId=&amp;relation=&amp;subject=&amp;atRevision=&amp;cursor=&amp;limit=</c>.</summary>
public sealed record ReadTuplesQueryTuples(TupleFilterContracts Filter, long? AtRevision, string? Cursor, int Limit) : IQueryCqrs<PageContracts<TupleViewContracts>>;

/// <summary>GET <c>/v1/rebac/tuples/changes?after=&amp;limit=</c>: Relationship writes and deletes after a revision (watch).</summary>
public sealed record TupleChangesQueryTuples(long After, int Limit) : IQueryCqrs<PageContracts<TupleChangeViewContracts>>;

internal static class TupleSupportTuples
{
    public const int MaxWrites = 1000;

    public static IQueryable<RelationTuple> Match(IQueryable<RelationTuple> q, TupleFilterContracts f)
    {
        if (!Identifiers.IsType(f.ObjectType)) throw new DomainValidationExceptionDomain("filter.objectType is required.");
        q = q.Where(t => t.ObjectType == f.ObjectType);
        if (f.ObjectId is { } oid) q = q.Where(t => t.ObjectId == oid);
        if (f.Relation is { } rel) q = q.Where(t => t.Relation == rel);
        if (f.SubjectType is { } st) q = q.Where(t => t.SubjectType == st);
        if (f.SubjectId is { } sid) q = q.Where(t => t.SubjectId == sid);
        if (f.SubjectRelation is { } sr) q = q.Where(t => t.SubjectRelation == sr);
        return q;
    }

    public static async Task CheckPreconditionsAsync(IRebacDbContextAbstractions db, IReadOnlyList<PreconditionContracts>? preconditions, CancellationToken ct)
    {
        foreach (var p in preconditions ?? [])
        {
            var exists = await Match(db.Tuples.Where(t => t.Live), p.Filter).AnyAsync(ct);
            var ok = p.Operation switch
            {
                "must_exist" => exists,
                "must_not_exist" => !exists,
                _ => throw new DomainValidationExceptionDomain("precondition operation must be must_exist or must_not_exist."),
            };
            if (!ok) throw new PreconditionFailedException($"Precondition {p.Operation} failed for {Describe(p.Filter)}.");
        }
    }

    public static string Describe(TupleFilterContracts f) =>
        $"{f.ObjectType}:{f.ObjectId ?? "*"}#{f.Relation ?? "*"}@{f.SubjectType ?? "*"}:{f.SubjectId ?? "*"}" + (f.SubjectRelation is { Length: > 0 } r ? "#" + r : "");

    public static TupleViewContracts View(RelationTuple t) => new(t.Key.ToString(), t.ExpiresAt, t.CreatedRevision, t.CreatedBy, t.CreatedAt);
}

public sealed class WriteTuplesCommandHandlerTuples(IRebacDbContextAbstractions db, IRevisionWriterPersistence writer, ICallerSecurity caller, TimeProvider time)
    : ICommandHandlerCqrs<WriteTuplesCommandTuples, WriteResultContracts>
{
    public async Task<WriteResultContracts> HandleAsync(WriteTuplesCommandTuples command, CancellationToken ct)
    {
        var writes = command.Input.Writes ?? [];
        if (writes.Count == 0) throw new DomainValidationExceptionDomain("writes is empty.");
        if (writes.Count > TupleSupportTuples.MaxWrites) throw new DomainValidationExceptionDomain($"At most {TupleSupportTuples.MaxWrites} writes per call.");
        var now = time.GetUtcNow();
        var parsed = writes.Select(w => (Op: w.Operation?.ToLowerInvariant(), Key: TupleKey.Parse(w.Tuple), w.ExpiresAt)).ToList();
        if (parsed.Any(w => w.Op is not ("touch" or "create" or "delete")))
            throw new DomainValidationExceptionDomain("operation must be touch, create or delete.");
        if (parsed.Any(w => w.ExpiresAt is { } e && e <= now)) throw new DomainValidationExceptionDomain("expiresAt must be in the future.");
        if (parsed.GroupBy(w => w.Key).Any(g => g.Count() > 1)) throw new DomainValidationExceptionDomain("A relationship appears twice in one request.");

        var (revision, _) = await writer.WriteAsync("tuples.written", async rev =>
        {
            var text = await db.Schemas.OrderByDescending(s => s.Version).Select(s => s.Text).FirstOrDefaultAsync(ct)
                       ?? throw new ConflictExceptionDomain("Write a schema first (PUT /v1/rebac/schema).", "no_schema");
            var schema = SchemaParser.Parse(text);
            foreach (var w in parsed.Where(w => w.Op != "delete")) TupleRules.Ensure(schema, w.Key);
            await TupleSupportTuples.CheckPreconditionsAsync(db, command.Input.Preconditions, ct);

            int created = 0, refreshed = 0, deleted = 0;
            var additions = new List<RelationTuple>();
            foreach (var (op, key, expiresAt) in parsed)
            {
                var subjectRelation = key.SubjectRelation ?? "";
                var existing = await db.Tuples.FirstOrDefaultAsync(t => t.Live && t.ObjectType == key.ObjectType && t.ObjectId == key.ObjectId
                    && t.Relation == key.Relation && t.SubjectType == key.SubjectType && t.SubjectId == key.SubjectId && t.SubjectRelation == subjectRelation, ct);
                switch (op)
                {
                    case "create" when existing is not null:
                        throw new ConflictExceptionDomain($"{key} already exists.", "tuple_exists");
                    case "touch" when existing is not null && existing.ExpiresAt == expiresAt:
                        continue;
                    case "delete" when existing is null:
                        continue;
                }
                if (existing is not null)
                {
                    existing.Live = false;
                    existing.DeletedRevision = rev;
                    existing.DeletedAt = now;
                    if (op == "delete") deleted++; else refreshed++;
                }
                if (op != "delete")
                {
                    additions.Add(new RelationTuple
                    {
                        ObjectType = key.ObjectType, ObjectId = key.ObjectId, Relation = key.Relation, SubjectType = key.SubjectType,
                        SubjectId = key.SubjectId, SubjectRelation = subjectRelation, ExpiresAt = expiresAt, CreatedRevision = rev,
                        CreatedAt = now, CreatedBy = caller.Id,
                    });
                    if (existing is null) created++;
                }
            }
            // Retire old versions before inserting new ones (one live row per relationship, enforced by a unique index).
            await db.SaveChangesAsync(ct);
            db.Tuples.AddRange(additions);
            return (true, $"{created} created, {refreshed} refreshed, {deleted} deleted" +
                          (parsed.Count <= 5 ? ": " + string.Join(", ", parsed.Select(p => $"{p.Op} {p.Key}")) : ""));
        }, ct);
        return new WriteResultContracts(revision);
    }
}

public sealed class DeleteTuplesCommandHandlerTuples(IRebacDbContextAbstractions db, IRevisionWriterPersistence writer, TimeProvider time) : ICommandHandlerCqrs<DeleteTuplesCommandTuples, DeleteResultContracts>
{
    public const int MaxDelete = 100_000;

    public async Task<DeleteResultContracts> HandleAsync(DeleteTuplesCommandTuples command, CancellationToken ct)
    {
        var now = time.GetUtcNow();
        var (revision, count) = await writer.WriteAsync("tuples.deleted", async rev =>
        {
            await TupleSupportTuples.CheckPreconditionsAsync(db, command.Input.Preconditions, ct);
            var q = TupleSupportTuples.Match(db.Tuples.Where(t => t.Live), command.Input.Filter);
            if (await q.CountAsync(ct) > MaxDelete) throw new DomainValidationExceptionDomain($"The filter matches more than {MaxDelete} relationships; narrow it.");
            var n = await q.ExecuteUpdateAsync(s => s.SetProperty(t => t.Live, false).SetProperty(t => t.DeletedRevision, rev).SetProperty(t => t.DeletedAt, now), ct);
            return (n, $"Deleted {n} relationships matching {TupleSupportTuples.Describe(command.Input.Filter)}");
        }, ct);
        return new DeleteResultContracts(count, revision);
    }
}

public sealed class ReadTuplesQueryHandlerTuples([FromKeyedServices(DataSourcesCqrs.Read)] IRebacDbContextAbstractions db, TimeProvider time)
    : IQueryHandlerCqrs<ReadTuplesQueryTuples, PageContracts<TupleViewContracts>>
{
    public async Task<PageContracts<TupleViewContracts>> HandleAsync(ReadTuplesQueryTuples query, CancellationToken ct)
    {
        var limit = Math.Clamp(query.Limit <= 0 ? 100 : query.Limit, 1, 1000);
        var after = string.IsNullOrEmpty(query.Cursor) ? 0L : long.TryParse(query.Cursor, out var c) ? c : throw new DomainValidationExceptionDomain("Invalid cursor.");
        var q = db.Tuples.AsNoTracking();
        q = query.AtRevision is long r
            ? q.Where(t => t.CreatedRevision <= r && (t.DeletedRevision == null || t.DeletedRevision > r))
            : q.Where(t => t.Live);
        var now = time.GetUtcNow();
        var rows = await TupleSupportTuples.Match(q, query.Filter).Where(t => t.Id > after && (t.ExpiresAt == null || t.ExpiresAt > now))
            .OrderBy(t => t.Id).Take(limit + 1).ToListAsync(ct);
        var page = rows.Take(limit).ToList();
        return new PageContracts<TupleViewContracts>(page.Select(TupleSupportTuples.View).ToList(), rows.Count > limit ? page[^1].Id.ToString() : null);
    }
}

/// <summary>
/// Events are grouped by revision: a page never splits one revision, and never skips one (writes and deletes are read
/// separately up to a common horizon).
/// </summary>
public sealed class TupleChangesQueryHandlerTuples([FromKeyedServices(DataSourcesCqrs.Read)] IRebacDbContextAbstractions db) : IQueryHandlerCqrs<TupleChangesQueryTuples, PageContracts<TupleChangeViewContracts>>
{
    public async Task<PageContracts<TupleChangeViewContracts>> HandleAsync(TupleChangesQueryTuples query, CancellationToken ct)
    {
        var limit = Math.Clamp(query.Limit <= 0 ? 100 : query.Limit, 1, 1000);
        var after = query.After;
        var take = limit + 1;
        var writes = await db.Tuples.AsNoTracking().Where(t => t.CreatedRevision > after)
            .OrderBy(t => t.CreatedRevision).Take(take).ToListAsync(ct);
        var deletes = await db.Tuples.AsNoTracking().Where(t => t.DeletedRevision != null && t.DeletedRevision > after)
            .OrderBy(t => t.DeletedRevision).Take(take).ToListAsync(ct);

        // Revisions up to the horizon are complete in both lists.
        var horizon = long.MaxValue;
        if (writes.Count == take) horizon = Math.Min(horizon, writes[^1].CreatedRevision - 1);
        if (deletes.Count == take) horizon = Math.Min(horizon, deletes[^1].DeletedRevision!.Value - 1);
        if (horizon <= after)
        {
            // One revision larger than a page: return it whole.
            horizon = Math.Min(writes.Count > 0 ? writes[0].CreatedRevision : long.MaxValue, deletes.Count > 0 ? deletes[0].DeletedRevision!.Value : long.MaxValue);
            var h = horizon;
            writes = await db.Tuples.AsNoTracking().Where(t => t.CreatedRevision == h).ToListAsync(ct);
            deletes = await db.Tuples.AsNoTracking().Where(t => t.DeletedRevision == h).ToListAsync(ct);
        }

        var events = writes.Where(t => t.CreatedRevision <= horizon).Select(t => new TupleChangeViewContracts(t.CreatedRevision, "write", t.Key.ToString(), t.CreatedAt))
            .Concat(deletes.Where(t => t.DeletedRevision <= horizon).Select(t => new TupleChangeViewContracts(t.DeletedRevision!.Value, "delete", t.Key.ToString(), t.DeletedAt ?? t.CreatedAt)))
            .OrderBy(e => e.Revision).ThenBy(e => e.Operation == "delete" ? 0 : 1).ToList();
        var more = horizon != long.MaxValue;
        return new PageContracts<TupleChangeViewContracts>(events, more && events.Count > 0 ? events[^1].Revision.ToString() : null);
    }
}
