using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Directory.Application.Features.Internal.ProvisioningGroups;
using Nexid.Common.Hosting;

namespace Nexid.Directory.Api.Endpoints.Internal.ProvisioningGroups;

/// <summary>POST <c>/internal/provisioning/groups/{id:guid}/replace</c>: Replace group (SCIM).</summary>
public sealed class ReplaceProvisioningGroups : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal/provisioning");
        group.MapPost("/groups/{id:guid}/replace", (Guid id, ProvisionGroupRequestContracts r, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new ReplaceCommandProvisioningGroups(id, r), ct));
    }
}
