using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Rbac.Application.Contracts;

namespace Nexid.Authz.Rbac.Application.Features.Assignments;

/// <summary>GET <c>/v1/rbac/assignments?subject=&amp;role=&amp;scope=&amp;includeExpired=&amp;cursor=&amp;limit=</c>.</summary>
public sealed record ListAssignmentsQueryAssignments(string? Subject, string? Role, string? Scope, bool IncludeExpired, string? Cursor, int Limit)
    : IQueryCqrs<PageContracts<AssignmentViewContracts>>;
