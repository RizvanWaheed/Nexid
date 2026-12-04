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

namespace Nexid.Authz.Rbac.Api.Endpoints.Management.Roles;

/// <summary>POST <c>/v1/rbac/roles</c>: Create a role</summary>
public sealed class CreateRoles : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Management()
            .MapPost("/roles", (RoleInputContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.SendAsync(new CreateRoleCommandRoles(input), ct).ToHttpResultAsync())
            .WithName("rbac.roles.create")
            .WithSummary("Create a role");
}
