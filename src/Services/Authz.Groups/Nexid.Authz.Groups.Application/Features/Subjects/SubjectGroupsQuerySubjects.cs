using Nexid.Common.Cqrs;
using Nexid.Authz.Groups.Application.Contracts;

namespace Nexid.Authz.Groups.Application.Features.Subjects;

/// <summary>GET <c>/v1/groups/subjects/{subject}/groups</c>: Every group of a subject with the path that makes it a member (static memberships; pass attributes to the check API for dynamic groups).</summary>
public sealed record SubjectGroupsQuerySubjects(string Subject) : IQueryCqrs<SubjectGroupsViewContracts>;
