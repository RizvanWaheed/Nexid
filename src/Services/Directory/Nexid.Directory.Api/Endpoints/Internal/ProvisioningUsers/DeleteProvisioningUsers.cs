using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Directory.Application.Features.Internal.ProvisioningUsers;
using Nexid.Common.Hosting;

namespace Nexid.Directory.Api.Endpoints.Internal.ProvisioningUsers;

/// <summary>POST <c>/internal/provisioning/users/{id:guid}/delete</c>: Delete user (SCIM).</summary>
public sealed class DeleteProvisioningUsers : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal/provisioning");
        group.MapPost("/users/{id:guid}/delete", (Guid id, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new DeleteCommandProvisioningUsers(id), ct).ToHttpResultAsync());
    }
}
