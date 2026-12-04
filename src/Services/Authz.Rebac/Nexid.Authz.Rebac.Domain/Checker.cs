using Nexid.Authz.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Authz.Rebac.Domain;

/// <summary>Reads live tuples at the revision of one check (implemented over the database with a per-revision cache).</summary>
public interface ITupleReader
{
    /// <summary>Tuples <c>objectType:objectId#relation@…</c> live at the reader's revision.</summary>
    Task<IReadOnlyList<TupleKey>> ReadAsync(string objectType, string objectId, string relation, CancellationToken ct);
}

/// <summary>The subject of a check: an object (<c>user:alice</c>) or a userset (<c>group:finance#member</c>).</summary>
public sealed record SubjectRef(string Type, string Id, string? Relation = null)
{
    public override string ToString() => Relation is null ? $"{Type}:{Id}" : $"{Type}:{Id}#{Relation}";
}

public sealed record CheckResult(bool Allowed, IReadOnlyList<string> Path, IReadOnlyList<string> Trace, int Lookups);

/// <summary>Thrown when a check exceeds the depth or lookup budget; the decision is Indeterminate, never allow.</summary>
public sealed class CheckLimitException(string message) : Exception(message);

/// <summary>
/// Zanzibar check: is <c>subject</c> in <c>object#permission</c>? Relations are answered from tuples (direct subjects,
/// wildcards and usersets, recursively); permissions evaluate their expression. Sub-results are memoised per check,
/// cycles in the data terminate (an in-progress question answers "no" on its second visit), and depth and lookups are
/// bounded.
/// </summary>
public sealed class Checker(Schema schema, ITupleReader reader, int maxDepth = 50, int maxLookups = 10_000)
{
    private readonly Dictionary<string, bool> _memo = new(StringComparer.Ordinal);
    private readonly HashSet<string> _inProgress = new(StringComparer.Ordinal);
    private List<string>? _trace;
    private int _lookups;
    private int _cycleCuts;

    public async Task<CheckResult> CheckAsync(string objectType, string objectId, string permission, SubjectRef subject, bool explain, CancellationToken ct)
    {
        _trace = explain ? [] : null;
        var type = schema.Find(objectType) ?? throw new DomainValidationExceptionDomain($"Unknown type '{objectType}'.");
        if (!type.Has(permission)) throw new DomainValidationExceptionDomain($"'{objectType}' has no relation or permission '{permission}'.");
        var path = new List<string>();
        var allowed = await CheckAsync(objectType, objectId, permission, subject, 0, path, ct);
        path.Reverse();
        return new CheckResult(allowed, allowed ? path : [], _trace ?? [], _lookups);
    }

    private async Task<bool> CheckAsync(string objectType, string objectId, string name, SubjectRef subject, int depth, List<string> path, CancellationToken ct)
    {
        if (depth > maxDepth) throw new CheckLimitException($"Check exceeded the maximum depth of {maxDepth}.");
        // A userset subject is in its own userset.
        if (subject.Relation == name && subject.Type == objectType && subject.Id == objectId)
        {
            path.Add($"{objectType}:{objectId}#{name}");
            return true;
        }
        var key = $"{objectType}:{objectId}#{name}";
        if (_memo.TryGetValue(key, out var known))
        {
            if (known) path.Add(key);
            return known;
        }
        if (!_inProgress.Add(key))
        {
            _cycleCuts++; // cycle in the data: answer "no" on this branch
            return false;
        }
        var cutsBefore = _cycleCuts;
        try
        {
            var type = schema.Find(objectType);
            bool result;
            if (type is null) result = false;
            else if (type.Relations.TryGetValue(name, out _)) result = await RelationAsync(objectType, objectId, name, subject, depth, path, ct);
            else if (type.Permissions.TryGetValue(name, out var permission)) result = await RewriteAsync(objectType, objectId, permission.Expression, subject, depth, path, ct);
            else result = false; // an arrow target type without this permission contributes nothing
            // A negative answer reached by cutting a cycle may be incomplete: only memoise it when no cut happened below.
            if (result || _cycleCuts == cutsBefore) _memo[key] = result;
            if (result) path.Add(key);
            _trace?.Add($"{new string(' ', Math.Min(depth, 20) * 2)}{key} {(result ? "✓" : "✗")}");
            return result;
        }
        finally
        {
            _inProgress.Remove(key);
        }
    }

    private async Task<bool> RelationAsync(string objectType, string objectId, string relation, SubjectRef subject, int depth, List<string> path, CancellationToken ct)
    {
        var tuples = await ReadAsync(objectType, objectId, relation, ct);
        foreach (var t in tuples)
        {
            if (t.SubjectType == subject.Type && t.SubjectRelation == subject.Relation && (t.SubjectId == subject.Id || (t.SubjectId == TupleKey.Wildcard && subject.Relation is null)))
            {
                path.Add(t.ToString());
                return true;
            }
        }
        foreach (var t in tuples.Where(t => t.SubjectRelation is not null))
        {
            if (await CheckAsync(t.SubjectType, t.SubjectId, t.SubjectRelation!, subject, depth + 1, path, ct))
            {
                path.Add(t.ToString());
                return true;
            }
        }
        return false;
    }

    private async Task<bool> RewriteAsync(string objectType, string objectId, Rewrite rewrite, SubjectRef subject, int depth, List<string> path, CancellationToken ct)
    {
        switch (rewrite)
        {
            case NilRewrite:
                return false;
            case ComputedRewrite c:
                return await CheckAsync(objectType, objectId, c.Name, subject, depth + 1, path, ct);
            case UnionRewrite u:
                foreach (var child in u.Children)
                    if (await RewriteAsync(objectType, objectId, child, subject, depth, path, ct)) return true;
                return false;
            case IntersectionRewrite i:
            {
                var scratch = new List<string>();
                foreach (var child in i.Children)
                    if (!await RewriteAsync(objectType, objectId, child, subject, depth, scratch, ct)) return false;
                path.AddRange(scratch);
                return true;
            }
            case ExclusionRewrite e:
            {
                var scratch = new List<string>();
                if (!await RewriteAsync(objectType, objectId, e.Base, subject, depth, scratch, ct)) return false;
                var cuts = _cycleCuts;
                if (await RewriteAsync(objectType, objectId, e.Subtract, subject, depth, [], ct)) return false;
                // "Not in the excluded set" must not rest on a branch cut by a cycle: that would fail open.
                if (_cycleCuts != cuts) throw new CheckLimitException("The excluded set could not be resolved because the relationships form a cycle.");
                path.AddRange(scratch);
                return true;
            }
            case ArrowRewrite a:
                foreach (var t in await ReadAsync(objectType, objectId, a.Tupleset, ct))
                {
                    if (t.SubjectRelation is not null || t.SubjectId == TupleKey.Wildcard) continue;
                    if (await CheckAsync(t.SubjectType, t.SubjectId, a.Computed, subject, depth + 1, path, ct))
                    {
                        path.Add(t.ToString());
                        return true;
                    }
                }
                return false;
            default:
                throw new InvalidOperationException($"Unknown rewrite {rewrite.GetType().Name}.");
        }
    }

    private Task<IReadOnlyList<TupleKey>> ReadAsync(string objectType, string objectId, string relation, CancellationToken ct)
    {
        if (++_lookups > maxLookups) throw new CheckLimitException($"Check exceeded {maxLookups} tuple lookups.");
        return reader.ReadAsync(objectType, objectId, relation, ct);
    }
}
