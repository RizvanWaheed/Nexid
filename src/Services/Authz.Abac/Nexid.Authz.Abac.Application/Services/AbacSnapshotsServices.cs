using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Nexid.Authz.Abac.Application.Abstractions;
using Nexid.Authz.Abac.Domain;
using Nexid.Authz.Contracts;
using Nexid.Authz.Persistence;
using Nexid.Authz.Expressions;
using Nexid.Authz.SharedKernel;

namespace Nexid.Authz.Abac.Application.Services;

/// <summary>Compiled policies and stored attributes, cached per tenant revision.</summary>
public sealed class AbacSnapshotsServices(IAbacDbContextAbstractions db, SnapshotCachePersistence cache)
{
    public Task<(PolicySnapshot Snapshot, long Revision)> PoliciesAsync(ConsistencyContracts? consistency, CancellationToken ct) =>
        cache.GetAsync("abac.policies", consistency, async (revision, c) =>
        {
            var policies = await db.Policies.AsNoTracking().ToListAsync(c);
            var settings = await db.Settings.AsNoTracking().FirstOrDefaultAsync(c);
            return new PolicySnapshot(policies, settings?.PolicyAlgorithm ?? CombiningAlgorithm.DenyOverrides, revision);
        }, ct);

    /// <summary>Stored attributes of <c>type:id</c> (empty when none), as runtime values.</summary>
    public Task<Dictionary<string, object?>> AttributesAsync(string key, long revision, CancellationToken ct) =>
        cache.GetForRevisionAsync("abac.attributes", key, revision, async c =>
        {
            var json = await db.AttributeRecords.AsNoTracking().Where(r => r.Key == key).Select(r => r.AttributesJson).FirstOrDefaultAsync(c);
            if (json is null) return new Dictionary<string, object?>(StringComparer.Ordinal);
            using var doc = JsonDocument.Parse(json);
            return Values.FromJson(doc.RootElement) as Dictionary<string, object?> ?? new Dictionary<string, object?>(StringComparer.Ordinal);
        }, ct);
}
