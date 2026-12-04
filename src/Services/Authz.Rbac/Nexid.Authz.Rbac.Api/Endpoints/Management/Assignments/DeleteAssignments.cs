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

/// <summary>DELETE <c>/v1/rbac/assignments/{id}</c>: Revoke a role assignment</summary>
public sealed class DeleteAssignments : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Management()
            .MapDelete("/assignments/{id:guid}", (Guid id, IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.SendAsync(new RevokeAssignmentCommandAssignments(id), ct).ToHttpResultAsync())
            .WithName("rbac.assignments.delete")
            .WithSummary("Revoke a role assignment");
}
