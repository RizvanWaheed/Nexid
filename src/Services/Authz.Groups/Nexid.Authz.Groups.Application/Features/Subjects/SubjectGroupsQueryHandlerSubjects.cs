using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Groups.Application.Contracts;
using Nexid.Authz.Groups.Application.Services;

namespace Nexid.Authz.Groups.Application.Features.Subjects;

public sealed class SubjectGroupsQueryHandlerSubjects(GroupsEngineServices engine) : IQueryHandlerCqrs<SubjectGroupsQuerySubjects, SubjectGroupsViewContracts>
{
    public async Task<SubjectGroupsViewContracts> HandleAsync(SubjectGroupsQuerySubjects query, CancellationToken ct)
    {
        var subject = GroupsValidationFeatures.Member(query.Subject);
        var (groups, _, revision) = await engine.ResolveAsync(subject, null, new ConsistencyContracts(ConsistencyContracts.FullyConsistent), null, ct);
        return new SubjectGroupsViewContracts(subject.ToString(), groups, revision);
    }
}
