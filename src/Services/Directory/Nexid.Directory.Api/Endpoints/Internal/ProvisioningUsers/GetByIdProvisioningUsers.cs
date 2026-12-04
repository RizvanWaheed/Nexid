using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Directory.Application.Features.Internal.ProvisioningUsers;
using Nexid.Common.Hosting;

namespace Nexid.Directory.Api.Endpoints.Internal.ProvisioningUsers;

/// <summary>GET <c>/internal/provisioning/users/{id:guid}</c>: Get user (SCIM).</summary>
public sealed class GetByIdProvisioningUsers : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal/provisioning");
        group.MapGet("/users/{id:guid}", (Guid id, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new GetByIdQueryProvisioningUsers(id), ct).ToHttpResultAsync());
    }
}
