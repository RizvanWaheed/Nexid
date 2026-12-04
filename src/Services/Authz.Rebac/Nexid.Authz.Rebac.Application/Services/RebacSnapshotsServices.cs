using Microsoft.EntityFrameworkCore;
using Nexid.Authz.Contracts;
using Nexid.Authz.Persistence;
using Nexid.Authz.Rebac.Application.Abstractions;
using Nexid.Authz.Rebac.Domain;

namespace Nexid.Authz.Rebac.Application.Services;

/// <summary>The schema in force and tuple reads at a revision; both are immutable for a revision and cached.</summary>
public sealed class RebacSnapshotsServices(IRebacDbContextAbstractions db, SnapshotCachePersistence cache, TimeProvider time)
{
    public Task<(Schema Schema, long Revision)> SchemaAsync(ConsistencyContracts? consistency, CancellationToken ct) =>
        cache.GetAsync("rebac.schema", consistency, async (_, c) =>
        {
            var text = await db.Schemas.AsNoTracking().OrderByDescending(s => s.Version).Select(s => s.Text).FirstOrDefaultAsync(c);
            return text is null ? Schema.Empty : SchemaParser.Parse(text);
        }, ct);

    public ITupleReader ReaderAt(long revision) => new DbTupleReader(db, cache, revision, time);

    private sealed class DbTupleReader(IRebacDbContextAbstractions db, SnapshotCachePersistence cache, long revision, TimeProvider time) : ITupleReader
    {
        public async Task<IReadOnlyList<TupleKey>> ReadAsync(string objectType, string objectId, string relation, CancellationToken ct)
        {
            var rows = await cache.GetForRevisionAsync("rebac.tuples", $"{objectType}:{objectId}#{relation}", revision, c =>
                db.Tuples.AsNoTracking()
                    .Where(t => t.ObjectType == objectType && t.ObjectId == objectId && t.Relation == relation
                                && t.CreatedRevision <= revision && (t.DeletedRevision == null || t.DeletedRevision > revision))
                    .Select(t => new Row(t.SubjectType, t.SubjectId, t.SubjectRelation, t.ExpiresAt))
                    .Take(50_000)
                    .ToListAsync(c), ct);
            var now = time.GetUtcNow();
            return rows.Where(r => r.ExpiresAt is null || r.ExpiresAt > now)
                .Select(r => new TupleKey(objectType, objectId, relation, r.SubjectType, r.SubjectId, r.SubjectRelation.Length == 0 ? null : r.SubjectRelation))
                .ToList();
        }
    }

    private sealed record Row(string SubjectType, string SubjectId, string SubjectRelation, DateTimeOffset? ExpiresAt);
}

/// <summary>Adds request-scoped (contextual) tuples to a reader, for "what if" checks and facts known only at request time.</summary>
public sealed class ContextualTupleReaderServices(ITupleReader inner, IReadOnlyList<TupleKey> contextual) : ITupleReader
{
    public async Task<IReadOnlyList<TupleKey>> ReadAsync(string objectType, string objectId, string relation, CancellationToken ct)
    {
        var stored = await inner.ReadAsync(objectType, objectId, relation, ct);
        var extra = contextual.Where(t => t.ObjectType == objectType && t.ObjectId == objectId && t.Relation == relation).ToList();
        return extra.Count == 0 ? stored : stored.Concat(extra).Distinct().ToList();
    }
}
