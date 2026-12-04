using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Directory.Application.Features.Internal.ProvisioningGroups;
using Nexid.Common.Hosting;

namespace Nexid.Directory.Api.Endpoints.Internal.ProvisioningGroups;

/// <summary>POST <c>/internal/provisioning/groups/{id:guid}/delete</c>: Delete group (SCIM).</summary>
public sealed class DeleteProvisioningGroups : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal/provisioning");
        group.MapPost("/groups/{id:guid}/delete", (Guid id, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new DeleteCommandProvisioningGroups(id), ct).ToHttpResultAsync());
    }
}
