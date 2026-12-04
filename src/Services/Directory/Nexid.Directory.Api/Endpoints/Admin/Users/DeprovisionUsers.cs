using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Directory.Application.Contracts;
using Nexid.Directory.Application.Features.Admin.Users;
using Nexid.Common.Hosting;

namespace Nexid.Directory.Api.Endpoints.Admin.Users;

/// <summary>POST <c>/api/admin/users/{id:guid}/deprovision</c>: Deprovision user.</summary>
public sealed class DeprovisionUsers : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/users");
        group.MapPost("/{id:guid}/deprovision", (Guid id, ReasonRequestContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new DeprovisionCommandUsers(id, input), ct).ToHttpResultAsync());
    }
}
