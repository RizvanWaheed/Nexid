using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Rbac.Application.Services;
using Nexid.Authz.Rbac.Domain;
using Nexid.Authz.SharedKernel;

namespace Nexid.Authz.Rbac.Application.Features.Check;

/// <summary>Without a scope, roles held anywhere count. Used by ABAC (<c>subject.roles</c>) and the decision point.</summary>
public sealed class RolesOfQueryHandlerCheck(RbacSnapshotsServices snapshots, TimeProvider time) : IQueryHandlerCqrs<RolesOfQueryCheck, NamesResponseContracts>
{
    public async Task<NamesResponseContracts> HandleAsync(RolesOfQueryCheck query, CancellationToken ct)
    {
        var subject = RbacValidationFeatures.Subject(query.Request.Subject);
        var subjects = new List<string> { subject.ToString() };
        subjects.AddRange((query.Request.Groups ?? []).Select(g => $"{SubjectKey.Group}:{g}"));
        var (graph, revision) = await snapshots.GraphAsync(null, ct);
        var assignments = await snapshots.AssignmentsAsync(subjects, revision, ct);
        var now = time.GetUtcNow();
        var applicable = query.Request.Scope is { } s
            ? RbacEvaluator.ActiveRoles(graph, assignments, subjects, RbacValidationFeatures.Scope(s), now)
            : assignments.Where(a => subjects.Contains(a.Subject) && a.IsActive(now) && graph.Contains(a.Role)).Select(a => new ActiveRole(a.Role, a.Subject, a.Scope)).ToList();
        var names = applicable.SelectMany(a => graph.Closure(a.Role)).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();
        return new NamesResponseContracts(names, revision);
    }
}
