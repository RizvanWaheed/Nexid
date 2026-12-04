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

/// <summary>POST <c>/v1/rbac/sod</c>: Create a separation-of-duty constraint</summary>
public sealed class CreateSod : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Management()
            .MapPost("/sod", (SodInputContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.SendAsync(new CreateSodCommandSod(input), ct).ToHttpResultAsync())
            .WithName("rbac.sod.create")
            .WithSummary("Create a separation-of-duty constraint");
}
