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

/// <summary>GET <c>/v1/rbac/roles/{name}</c>: Get a role</summary>
public sealed class GetRoles : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Management()
            .MapGet("/roles/{name}", (string name, IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.QueryAsync(new GetRoleQueryRoles(name), ct).OkOrNotFoundAsync())
            .WithName("rbac.roles.get")
            .WithSummary("Get a role");
}
