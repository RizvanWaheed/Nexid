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

/// <summary>DELETE <c>/v1/rbac/roles/{name}</c>: Delete a role (force=true also revokes its assignments)</summary>
public sealed class DeleteRoles : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Management()
            .MapDelete("/roles/{name}", (string name, bool? force, IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.SendAsync(new DeleteRoleCommandRoles(name, force == true), ct).ToHttpResultAsync())
            .WithName("rbac.roles.delete")
            .WithSummary("Delete a role (force=true also revokes its assignments)");
}
