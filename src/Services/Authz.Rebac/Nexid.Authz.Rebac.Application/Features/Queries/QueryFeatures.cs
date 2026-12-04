using Microsoft.EntityFrameworkCore;
using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Rebac.Application.Abstractions;
using Nexid.Authz.Rebac.Application.Contracts;
using Nexid.Authz.Rebac.Application.Services;
using Nexid.Authz.Rebac.Domain;
using Nexid.Authz.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Authz.Rebac.Application.Features.Queries;

/// <summary>POST <c>/v1/rebac/check</c>: Is the subject in <c>resource#permission</c>?</summary>
public sealed record RebacCheckQuery(RebacCheckRequestContracts Request) : IQueryCqrs<RebacCheckResponseContracts>;

/// <summary>POST <c>/v1/rebac/expand</c>: Who is in <c>resource#permission</c>, as a tree one level deep.</summary>
public sealed record ExpandQuery(ExpandRequestContracts Request) : IQueryCqrs<ExpandResponseContracts>;

/// <summary>POST <c>/v1/rebac/lookup-resources</c>: Which resources of a type the subject has the permission on.</summary>
public sealed record LookupResourcesQuery(LookupResourcesRequestContracts Request) : IQueryCqrs<LookupResponseContracts>;

/// <summary>POST <c>/v1/rebac/lookup-subjects</c>: Which subjects of a type have the permission on a resource.</summary>
public sealed record LookupSubjectsQuery(LookupSubjectsRequestContracts Request) : IQueryCqrs<LookupResponseContracts>;

internal static class RefsQueries
{
    public static (string Type, string Id) Object(string text, string field)
    {
        if (SubjectKey.TryParse(text, out var k) && k.Id != TupleKey.Wildcard) return (k.Type, k.Id);
        throw new DomainValidationExceptionDomain($"{field} must be type:id.");
    }

    public static SubjectRef Subject(string text)
    {
        var hash = text.IndexOf('#');
        var (type, id) = Object(hash < 0 ? text : text[..hash], "subject");
        var relation = hash < 0 ? null : text[(hash + 1)..];
        if (relation is not null && !Identifiers.IsType(relation)) throw new DomainValidationExceptionDomain("subject relation is invalid.");
        return new SubjectRef(type, id, relation);
    }
}

public sealed class RebacCheckQueryHandlerQueries(RebacEngineServices engine) : IQueryHandlerCqrs<RebacCheckQuery, RebacCheckResponseContracts>
{
    public async Task<RebacCheckResponseContracts> HandleAsync(RebacCheckQuery query, CancellationToken ct)
    {
        var r = query.Request;
        var (type, id) = RefsQueries.Object(r.Resource, "resource");
        var contextual = r.ContextualTuples?.Select(TupleKey.Parse).ToList();
        try
        {
            var (result, revision) = await engine.CheckAsync(type, id, r.Permission, RefsQueries.Subject(r.Subject), r.Consistency, contextual, r.Explain, ct);
            return new RebacCheckResponseContracts(result.Allowed, result.Path, revision, r.Explain ? result.Trace : null, result.Lookups);
        }
        catch (CheckLimitException ex)
        {
            throw new ConflictExceptionDomain(ex.Message, "check_limit");
        }
    }
}

public sealed class ExpandQueryHandlerQueries(RebacSnapshotsServices snapshots) : IQueryHandlerCqrs<ExpandQuery, ExpandResponseContracts>
{
    public async Task<ExpandResponseContracts> HandleAsync(ExpandQuery query, CancellationToken ct)
    {
        var (type, id) = RefsQueries.Object(query.Request.Resource, "resource");
        var (schema, revision) = await snapshots.SchemaAsync(query.Request.Consistency, ct);
        var definition = schema.Find(type) ?? throw new NotFoundExceptionDomain($"Type '{type}'");
        if (!definition.Has(query.Request.Permission)) throw new NotFoundExceptionDomain($"'{type}#{query.Request.Permission}'");
        var tree = await new Expander(schema, snapshots.ReaderAt(revision)).ExpandAsync(type, id, query.Request.Permission, ct);
        return new ExpandResponseContracts(tree, revision);
    }
}

/// <summary>
/// Candidate resources are the objects of the type that appear in live tuples, scanned in id order (at most
/// <see cref="ScanBudget"/> per call); each candidate is checked. Continue with the returned cursor while
/// <c>truncated</c> is true. Suited to lists of thousands of objects per type; index larger sets in your application.
/// </summary>
public sealed class LookupResourcesQueryHandlerQueries(IRebacDbContextAbstractions db, RebacSnapshotsServices snapshots) : IQueryHandlerCqrs<LookupResourcesQuery, LookupResponseContracts>
{
    public const int ScanBudget = 5000;

    public async Task<LookupResponseContracts> HandleAsync(LookupResourcesQuery query, CancellationToken ct)
    {
        var r = query.Request;
        var limit = Math.Clamp(r.Limit <= 0 ? 100 : r.Limit, 1, 1000);
        var subject = RefsQueries.Subject(r.Subject);
        var (schema, revision) = await snapshots.SchemaAsync(r.Consistency, ct);
        var type = schema.Find(r.ResourceType) ?? throw new NotFoundExceptionDomain($"Type '{r.ResourceType}'");
        if (!type.Has(r.Permission)) throw new NotFoundExceptionDomain($"'{r.ResourceType}#{r.Permission}'");
        var reader = snapshots.ReaderAt(revision);
        var after = r.Cursor ?? "";
        var results = new List<string>();
        var scanned = 0;
        string? last = null;
        while (results.Count < limit && scanned < ScanBudget)
        {
            var from = last ?? after;
            var batch = await db.Tuples.AsNoTracking()
                .Where(t => t.ObjectType == r.ResourceType && t.CreatedRevision <= revision && (t.DeletedRevision == null || t.DeletedRevision > revision)
                            && string.Compare(t.ObjectId, from) > 0)
                .Select(t => t.ObjectId).Distinct().OrderBy(x => x).Take(200).ToListAsync(ct);
            if (batch.Count == 0) { last = null; break; }
            foreach (var objectId in batch)
            {
                scanned++;
                last = objectId;
                try
                {
                    if ((await new Checker(schema, reader).CheckAsync(r.ResourceType, objectId, r.Permission, subject, false, ct)).Allowed)
                        results.Add($"{r.ResourceType}:{objectId}");
                }
                catch (CheckLimitException)
                {
                    // Skipped: undecidable within limits, never reported as accessible.
                }
                if (results.Count >= limit || scanned >= ScanBudget) break;
            }
            if (batch.Count < 200 && last == batch[^1] && results.Count < limit && scanned < ScanBudget) { last = null; break; }
        }
        return new LookupResponseContracts(results, last, revision, last is not null);
    }
}

/// <summary>Like <see cref="LookupResourcesQueryHandlerQueries"/>, over the subjects of a type that appear in live tuples (and <c>type:*</c>).</summary>
public sealed class LookupSubjectsQueryHandlerQueries(IRebacDbContextAbstractions db, RebacSnapshotsServices snapshots) : IQueryHandlerCqrs<LookupSubjectsQuery, LookupResponseContracts>
{
    public async Task<LookupResponseContracts> HandleAsync(LookupSubjectsQuery query, CancellationToken ct)
    {
        var r = query.Request;
        var limit = Math.Clamp(r.Limit <= 0 ? 100 : r.Limit, 1, 1000);
        var (type, id) = RefsQueries.Object(r.Resource, "resource");
        if (!Identifiers.IsType(r.SubjectType)) throw new DomainValidationExceptionDomain("subjectType is required.");
        var (schema, revision) = await snapshots.SchemaAsync(r.Consistency, ct);
        var definition = schema.Find(type) ?? throw new NotFoundExceptionDomain($"Type '{type}'");
        if (!definition.Has(r.Permission)) throw new NotFoundExceptionDomain($"'{type}#{r.Permission}'");
        var reader = snapshots.ReaderAt(revision);
        var after = r.Cursor ?? "";
        var results = new List<string>();
        var scanned = 0;
        string? last = null;
        while (results.Count < limit && scanned < LookupResourcesQueryHandlerQueries.ScanBudget)
        {
            var from = last ?? after;
            var batch = await db.Tuples.AsNoTracking()
                .Where(t => t.SubjectType == r.SubjectType && t.SubjectRelation == "" && t.CreatedRevision <= revision
                            && (t.DeletedRevision == null || t.DeletedRevision > revision) && string.Compare(t.SubjectId, from) > 0)
                .Select(t => t.SubjectId).Distinct().OrderBy(x => x).Take(200).ToListAsync(ct);
            if (batch.Count == 0) { last = null; break; }
            foreach (var subjectId in batch)
            {
                scanned++;
                last = subjectId;
                try
                {
                    if ((await new Checker(schema, reader).CheckAsync(type, id, r.Permission, new SubjectRef(r.SubjectType, subjectId), false, ct)).Allowed)
                        results.Add($"{r.SubjectType}:{subjectId}");
                }
                catch (CheckLimitException)
                {
                    // Skipped: undecidable within limits.
                }
                if (results.Count >= limit || scanned >= LookupResourcesQueryHandlerQueries.ScanBudget) break;
            }
            if (batch.Count < 200 && last == batch[^1] && results.Count < limit) { last = null; break; }
        }
        return new LookupResponseContracts(results, last, revision, last is not null);
    }
}
