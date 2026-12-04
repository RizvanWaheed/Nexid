using Nexid.Authz;
using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Rbac.Application.Services;
using Nexid.Authz.SharedKernel;

namespace Nexid.Authz.Rbac.Application.Features.Entitlements;

/// <summary>
/// Every active assignment of the subject and of the groups passed in: the role and the roles it inherits (as
/// <c>role</c> or <c>role@scope</c>) and their permissions (<c>type:action</c> or <c>type:action@scope</c>).
/// </summary>
public sealed class EntitlementsQueryHandlerEntitlements(RbacSnapshotsServices snapshots, TimeProvider time) : IQueryHandlerCqrs<EntitlementsQueryEntitlements, EngineEntitlementsContracts>
{
    public async Task<EngineEntitlementsContracts> HandleAsync(EntitlementsQueryEntitlements query, CancellationToken ct)
    {
        var subject = RbacValidationFeatures.Subject(query.Request.Subject);
        var subjects = new List<string> { subject.ToString() };
        subjects.AddRange((query.Request.Groups ?? []).Select(g => $"{SubjectKey.Group}:{g}"));
        var (graph, revision) = await snapshots.GraphAsync(null, ct);
        var assignments = await snapshots.AssignmentsAsync(subjects, revision, ct);
        var now = time.GetUtcNow();

        var roles = new SortedSet<string>(StringComparer.Ordinal);
        var permissions = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var a in assignments.Where(a => subjects.Contains(a.Subject) && a.IsActive(now) && graph.Contains(a.Role)))
            foreach (var role in graph.Closure(a.Role))
            {
                roles.Add(EntitlementFormatContracts.Scoped(role, a.Scope));
                foreach (var p in graph.Find(role)?.Permissions ?? []) permissions.Add(EntitlementFormatContracts.Scoped(p, a.Scope));
            }
        return new EngineEntitlementsContracts(ServiceNames.Rbac, revision, Roles: [.. roles], Permissions: [.. permissions]);
    }
}
