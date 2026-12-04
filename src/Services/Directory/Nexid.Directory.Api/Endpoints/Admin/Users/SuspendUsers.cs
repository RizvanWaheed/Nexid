using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Directory.Application.Contracts;
using Nexid.Directory.Application.Features.Admin.Users;
using Nexid.Common.Hosting;

namespace Nexid.Directory.Api.Endpoints.Admin.Users;

/// <summary>POST <c>/api/admin/users/{id:guid}/suspend</c>: Suspend user.</summary>
public sealed class SuspendUsers : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/users");
        group.MapPost("/{id:guid}/suspend", (Guid id, ReasonRequestContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new SuspendCommandUsers(id, input), ct).ToHttpResultAsync());
    }
}
