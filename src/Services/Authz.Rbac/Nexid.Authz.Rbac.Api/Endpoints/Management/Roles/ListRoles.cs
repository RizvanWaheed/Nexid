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

/// <summary>GET <c>/v1/rbac/roles</c>: List roles, optionally those granting a permission</summary>
public sealed class ListRoles : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Management()
            .MapGet("/roles", (string? search, string? permission, IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.QueryAsync(new ListRolesQueryRoles(search, permission), ct))
            .WithName("rbac.roles.list")
            .WithSummary("List roles, optionally those granting a permission");
}
