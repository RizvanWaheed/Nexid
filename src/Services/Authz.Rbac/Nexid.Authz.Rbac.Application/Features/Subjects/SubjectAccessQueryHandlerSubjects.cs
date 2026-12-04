using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Rbac.Application.Contracts;
using Nexid.Authz.Rbac.Application.Services;
using Nexid.Authz.Rbac.Domain;
using Nexid.Authz.SharedKernel;

namespace Nexid.Authz.Rbac.Application.Features.Subjects;

public sealed class SubjectAccessQueryHandlerSubjects(RbacSnapshotsServices snapshots, ISubjectFactsClientContracts facts, TimeProvider time)
    : IQueryHandlerCqrs<SubjectAccessQuerySubjects, SubjectAccessViewContracts>
{
    public async Task<SubjectAccessViewContracts> HandleAsync(SubjectAccessQuerySubjects query, CancellationToken ct)
    {
        var subject = RbacValidationFeatures.Subject(query.Subject);
        var scope = RbacValidationFeatures.Scope(query.Scope);
        var groups = subject.Type == SubjectKey.Group ? [] : await facts.GroupsOfAsync(subject, null, ct);
        var subjects = new List<string> { subject.ToString() };
        subjects.AddRange(groups.Select(g => $"{SubjectKey.Group}:{g}"));
        var (graph, revision) = await snapshots.GraphAsync(new ConsistencyContracts(ConsistencyContracts.FullyConsistent), ct);
        var assignments = await snapshots.AssignmentsAsync(subjects, revision, ct);
        var now = time.GetUtcNow();
        var active = RbacEvaluator.ActiveRoles(graph, assignments, subjects, scope, now);
        return new SubjectAccessViewContracts(subject.ToString(), scope, groups,
            active.Select(a => new SubjectRoleViewContracts(a.Role, a.Via, a.Scope, graph.Closure(a.Role).Skip(1).ToList())).ToList(),
            RbacEvaluator.EffectivePermissions(graph, assignments, subjects, scope, now), revision);
    }
}
