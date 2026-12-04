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

/// <summary>PUT <c>/v1/rbac/roles/{name}</c>: Replace a role's permissions, inheritance and description</summary>
public sealed class UpdateRoles : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Management()
            .MapPut("/roles/{name}", (string name, RoleInputContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.SendAsync(new UpdateRoleCommandRoles(name, input), ct).ToHttpResultAsync())
            .WithName("rbac.roles.update")
            .WithSummary("Replace a role's permissions, inheritance and description");
}
