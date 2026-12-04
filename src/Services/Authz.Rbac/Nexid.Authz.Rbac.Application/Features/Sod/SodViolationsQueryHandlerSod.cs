using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Common.Cqrs;
using Nexid.Authz.Rbac.Application.Abstractions;
using Nexid.Authz.Rbac.Application.Contracts;
using Nexid.Authz.Rbac.Domain;

namespace Nexid.Authz.Rbac.Application.Features.Sod;

public sealed class SodViolationsQueryHandlerSod([FromKeyedServices(DataSourcesCqrs.Read)] IRbacDbContextAbstractions db, TimeProvider time)
    : IQueryHandlerCqrs<SodViolationsQuerySod, IReadOnlyList<SodViolationViewContracts>>
{
    public async Task<IReadOnlyList<SodViolationViewContracts>> HandleAsync(SodViolationsQuerySod query, CancellationToken ct)
    {
        var graph = new RoleGraph(await db.Roles.AsNoTracking().ToListAsync(ct), 0);
        var constraints = await db.SodConstraints.AsNoTracking().ToListAsync(ct);
        if (constraints.Count == 0) return [];
        var constrained = constraints.SelectMany(c => c.Roles).ToHashSet(StringComparer.Ordinal);
        var holders = graph.Roles.Where(r => graph.Closure(r.Name).Any(constrained.Contains)).Select(r => r.Name).ToList();
        var now = time.GetUtcNow();
        var assignments = await db.Assignments.AsNoTracking().Where(a => holders.Contains(a.Role)).ToListAsync(ct);
        var result = new List<SodViolationViewContracts>();
        foreach (var bySubject in assignments.Where(a => a.IsActive(now)).GroupBy(a => a.Subject))
        foreach (var a in bySubject)
        {
            var overlapping = bySubject.Where(o => RbacEvaluator.ScopesOverlap(o.Scope, a.Scope)).ToList();
            var held = overlapping.SelectMany(o => graph.Closure(o.Role)).ToHashSet(StringComparer.Ordinal);
            foreach (var c in constraints)
            {
                var hit = c.Roles.Where(held.Contains).ToList();
                if (hit.Count > c.MaxRoles && result.All(r => r.Subject != a.Subject || r.Constraint != c.Name))
                    result.Add(new SodViolationViewContracts(a.Subject, c.Name, hit, a.Scope));
            }
        }
        return result;
    }
}
