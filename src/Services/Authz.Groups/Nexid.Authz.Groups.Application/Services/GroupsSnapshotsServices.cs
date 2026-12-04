using Microsoft.EntityFrameworkCore;
using Nexid.Authz.Contracts;
using Nexid.Authz.Persistence;
using Nexid.Authz.Groups.Application.Abstractions;
using Nexid.Authz.Groups.Domain;

namespace Nexid.Authz.Groups.Application.Services;

/// <summary>Cached group graph and per-subject direct memberships, keyed by the tenant revision.</summary>
public sealed class GroupsSnapshotsServices(IGroupsDbContextAbstractions db, SnapshotCachePersistence cache)
{
    public Task<(GroupGraph Graph, long Revision)> GraphAsync(ConsistencyContracts? consistency, CancellationToken ct) =>
        cache.GetAsync("groups.graph", consistency, async (revision, c) =>
        {
            var groups = await db.Groups.AsNoTracking().ToListAsync(c);
            var edges = await db.Memberships.AsNoTracking().Where(m => m.Member.StartsWith("group:")).ToListAsync(c);
            var grants = await db.Grants.AsNoTracking().ToListAsync(c);
            return new GroupGraph(groups, edges, grants, revision);
        }, ct);

    public Task<List<Membership>> DirectAsync(string subject, long revision, CancellationToken ct) =>
        cache.GetForRevisionAsync("groups.direct", subject, revision,
            c => db.Memberships.AsNoTracking().Where(m => m.Member == subject).ToListAsync(c), ct);
}
