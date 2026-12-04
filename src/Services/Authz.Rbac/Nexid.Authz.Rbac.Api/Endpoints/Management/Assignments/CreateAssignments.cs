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

/// <summary>POST <c>/v1/rbac/assignments</c>: Assign a role to a user, client or group at a scope</summary>
public sealed class CreateAssignments : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Management()
            .MapPost("/assignments", (AssignmentInputContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.SendAsync(new AssignRoleCommandAssignments(input), ct).ToHttpResultAsync())
            .WithName("rbac.assignments.create")
            .WithSummary("Assign a role to a user, client or group at a scope");
}
