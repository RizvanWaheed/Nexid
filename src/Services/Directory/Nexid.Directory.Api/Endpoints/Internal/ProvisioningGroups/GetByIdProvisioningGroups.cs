using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Directory.Application.Features.Internal.ProvisioningGroups;
using Nexid.Common.Hosting;

namespace Nexid.Directory.Api.Endpoints.Internal.ProvisioningGroups;

/// <summary>GET <c>/internal/provisioning/groups/{id:guid}</c>: Get group (SCIM).</summary>
public sealed class GetByIdProvisioningGroups : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal/provisioning");
        group.MapGet("/groups/{id:guid}", (Guid id, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new GetByIdQueryProvisioningGroups(id), ct).ToHttpResultAsync());
    }
}
