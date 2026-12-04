using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Directory.Application.Features.Internal.ProvisioningUsers;
using Nexid.Common.Hosting;

namespace Nexid.Directory.Api.Endpoints.Internal.ProvisioningUsers;

/// <summary>POST <c>/internal/provisioning/users/{id:guid}/replace</c>: Replace user (SCIM).</summary>
public sealed class ReplaceProvisioningUsers : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal/provisioning");
        group.MapPost("/users/{id:guid}/replace", (Guid id, ProvisionUserRequestContracts r, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new ReplaceCommandProvisioningUsers(id, r), ct));
    }
}
