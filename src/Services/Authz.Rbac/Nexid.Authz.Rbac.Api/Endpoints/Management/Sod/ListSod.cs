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

namespace Nexid.Authz.Rbac.Api.Endpoints.Management.Sod;

/// <summary>GET <c>/v1/rbac/sod</c>: List separation-of-duty constraints</summary>
public sealed class ListSod : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Management()
            .MapGet("/sod", (IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.QueryAsync(new ListSodQuerySod(), ct))
            .WithName("rbac.sod.list")
            .WithSummary("List separation-of-duty constraints");
}
