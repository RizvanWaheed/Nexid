using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Nexid.Authz.Contracts;
using Nexid.Authz.Tenancy;
using Nexid.Authz.SharedKernel;

namespace Nexid.Authz.Persistence;

/// <summary><c>Authz:Engine</c>: freshness of the in-process caches of compiled configuration.</summary>
public sealed class EngineOptionsPersistence
{
    public const string Section = "Authz:Engine";

    /// <summary>
    /// How long a replica trusts the last revision it read (default 1 s). This bounds how stale a
    /// <c>minimize_latency</c> decision can be across replicas; <c>at_least_as_fresh</c> and <c>fully_consistent</c> always re-read it.
    /// </summary>
    public int RevisionCacheMilliseconds { get; set; } = 1000;

    /// <summary>Sliding lifetime of compiled snapshots (roles graph, policies, schema), keyed by revision.</summary>
    public int SnapshotMinutes { get; set; } = 10;
}

/// <summary>
/// Compiled, immutable per-tenant snapshots keyed by revision. A write increments the revision, so the next read builds
/// a new snapshot and the old one ages out; nothing is ever invalidated by hand.
/// </summary>
public sealed class SnapshotCachePersistence(IMemoryCache cache, IRevisionWriterPersistence revisions, ITenantContextTenancy tenant, IOptions<EngineOptionsPersistence> options)
{
    /// <summary>The revision a read must see for <paramref name="consistency"/>.</summary>
    public async Task<long> RevisionAsync(ConsistencyContracts? consistency, CancellationToken ct)
    {
        var tenantId = tenant.Require();
        var key = $"authz:rev:{tenantId}";
        long revision;
        if (consistency?.BypassCache != true && cache.TryGetValue(key, out long cached))
        {
            revision = cached;
        }
        else
        {
            revision = await revisions.CurrentAsync(ct);
            cache.Set(key, revision, TimeSpan.FromMilliseconds(Math.Max(0, options.Value.RevisionCacheMilliseconds)));
        }

        if (consistency is { Mode: ConsistencyContracts.AtLeastAsFresh, AtLeastRevision: long required } && revision < required)
            throw new PreconditionFailedException(
                $"Revision {required} is not visible yet (current {revision}); this replica may read from a lagging replica database.");
        return revision;
    }

    /// <summary>Snapshot <paramref name="name"/> at the revision required by <paramref name="consistency"/>.</summary>
    public async Task<(T Snapshot, long Revision)> GetAsync<T>(string name, ConsistencyContracts? consistency,
        Func<long, CancellationToken, Task<T>> build, CancellationToken ct) where T : class
    {
        var revision = await RevisionAsync(consistency, ct);
        var key = $"authz:snap:{name}:{tenant.Require()}:{revision}";
        if (cache.TryGetValue(key, out T? snapshot) && snapshot is not null) return (snapshot, revision);
        snapshot = await build(revision, ct);
        cache.Set(key, snapshot, new MemoryCacheEntryOptions { SlidingExpiration = TimeSpan.FromMinutes(Math.Max(1, options.Value.SnapshotMinutes)), Size = null });
        return (snapshot, revision);
    }

    /// <summary>Small per-key value cached for one revision (e.g. the assignments of one subject).</summary>
    public async Task<T> GetForRevisionAsync<T>(string name, string key, long revision, Func<CancellationToken, Task<T>> build, CancellationToken ct)
    {
        var cacheKey = $"authz:val:{name}:{tenant.Require()}:{revision}:{key}";
        if (cache.TryGetValue(cacheKey, out T? value) && value is not null) return value;
        value = await build(ct);
        cache.Set(cacheKey, value, TimeSpan.FromSeconds(60));
        return value;
    }
}
