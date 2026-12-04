using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Hosting;
using Nexid.Authz.Rbac.Application.Contracts;
using Nexid.Authz.Rbac.Application.Features.Assignments;
using Nexid.Authz.Rbac.Application.Features.Check;
using Nexid.Authz.Rbac.Application.Features.Roles;
using Nexid.Authz.Rbac.Application.Features.Sod;
using Nexid.Authz.Rbac.Application.Features.Subjects;
using Nexid.Common.Hosting;

namespace Nexid.Authz.Rbac.Api.Endpoints.Management.Assignments;

/// <summary>GET <c>/v1/rbac/assignments</c>: List role assignments by subject, role or covering scope</summary>
public sealed class ListAssignments : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Management()
            .MapGet("/assignments", (string? subject, string? role, string? scope, bool? includeExpired, string? cursor, int? limit, IDispatcherCqrs dispatcher, CancellationToken ct) =>
                dispatcher.QueryAsync(new ListAssignmentsQueryAssignments(subject, role, scope, includeExpired == true, cursor, limit ?? 100), ct))
            .WithName("rbac.assignments.list")
            .WithSummary("List role assignments by subject, role or covering scope");
}
