using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Directory.Application.Features.Internal.ProvisioningGroups;
using Nexid.Common.Hosting;

namespace Nexid.Directory.Api.Endpoints.Internal.ProvisioningGroups;

/// <summary>POST <c>/internal/provisioning/groups/{id:guid}/members</c>: Add member to group.</summary>
public sealed class AddMemberProvisioningGroups : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal/provisioning");
        group.MapPost("/groups/{id:guid}/members", (Guid id, GroupMembersChangeContracts c, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new AddMemberCommandProvisioningGroups(id, c), ct));
    }
}
