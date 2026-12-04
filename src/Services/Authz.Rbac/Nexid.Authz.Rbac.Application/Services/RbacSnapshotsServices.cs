using Microsoft.EntityFrameworkCore;
using Nexid.Authz.Contracts;
using Nexid.Authz.Persistence;
using Nexid.Authz.Rbac.Application.Abstractions;
using Nexid.Authz.Rbac.Domain;

namespace Nexid.Authz.Rbac.Application.Services;

/// <summary>Cached role graph and per-subject assignments, keyed by the tenant revision.</summary>
public sealed class RbacSnapshotsServices(IRbacDbContextAbstractions db, SnapshotCachePersistence cache)
{
    public Task<(RoleGraph Graph, long Revision)> GraphAsync(ConsistencyContracts? consistency, CancellationToken ct) =>
        cache.GetAsync("rbac.roles", consistency, async (revision, c) =>
            new RoleGraph(await db.Roles.AsNoTracking().ToListAsync(c), revision), ct);

    /// <summary>Assignments of the given subjects (a subject and its groups), cached per revision and subject set.</summary>
    public Task<List<RoleAssignment>> AssignmentsAsync(IReadOnlyCollection<string> subjects, long revision, CancellationToken ct)
    {
        var key = string.Join('|', subjects.Order(StringComparer.Ordinal));
        return cache.GetForRevisionAsync("rbac.assignments", key, revision, async c =>
        {
            var list = subjects.ToList();
            return await db.Assignments.AsNoTracking().Where(a => list.Contains(a.Subject)).ToListAsync(c);
        }, ct);
    }
}
