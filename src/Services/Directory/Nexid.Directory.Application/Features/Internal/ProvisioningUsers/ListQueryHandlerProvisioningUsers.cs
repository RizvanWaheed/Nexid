using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Services;

namespace Nexid.Directory.Application.Features.Internal.ProvisioningUsers;

/// <summary>Handles <see cref="ListQueryProvisioningUsers"/> (POST <c>/internal/provisioning/users/query</c>: Query users (SCIM filter)).</summary>
public sealed class ListQueryHandlerProvisioningUsers(ProvisioningService svc) : IQueryHandlerCqrs<ListQueryProvisioningUsers, ProvisionedUserPageContracts>
{
    public Task<ProvisionedUserPageContracts> HandleAsync(ListQueryProvisioningUsers query, CancellationToken ct)
    {
        var q = query.Q;
        return svc.QueryUsersAsync(q, ct);
    }
}
