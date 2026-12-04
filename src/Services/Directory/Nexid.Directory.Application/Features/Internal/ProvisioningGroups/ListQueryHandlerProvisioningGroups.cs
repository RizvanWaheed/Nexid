using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Services;

namespace Nexid.Directory.Application.Features.Internal.ProvisioningGroups;

/// <summary>Handles <see cref="ListQueryProvisioningGroups"/> (POST <c>/internal/provisioning/groups/query</c>: Query groups (SCIM filter)).</summary>
public sealed class ListQueryHandlerProvisioningGroups(ProvisioningService svc) : IQueryHandlerCqrs<ListQueryProvisioningGroups, ProvisionedGroupPageContracts>
{
    public Task<ProvisionedGroupPageContracts> HandleAsync(ListQueryProvisioningGroups query, CancellationToken ct)
    {
        var q = query.Q;
        return svc.QueryGroupsAsync(q, ct);
    }
}
