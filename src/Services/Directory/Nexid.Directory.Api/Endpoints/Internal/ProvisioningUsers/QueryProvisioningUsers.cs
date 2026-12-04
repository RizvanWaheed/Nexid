using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Directory.Application.Features.Internal.ProvisioningUsers;
using Nexid.Common.Hosting;

namespace Nexid.Directory.Api.Endpoints.Internal.ProvisioningUsers;

/// <summary>POST <c>/internal/provisioning/users/query</c>: Query users (SCIM filter).</summary>
public sealed class QueryProvisioningUsers : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal/provisioning");
        group.MapPost("/users/query", (ProvisioningQueryContracts q, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new ListQueryProvisioningUsers(q), ct));
    }
}
