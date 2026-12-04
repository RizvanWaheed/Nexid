using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Contracts;
using Nexid.Directory.Application.Services;

namespace Nexid.Directory.Application.Features.Admin.Users;

/// <summary>Handles <see cref="GetEntitlementsQueryUsers"/> (GET <c>/api/admin/users/{id:guid}/entitlements</c>: List entitlements of user).</summary>
public sealed class GetEntitlementsQueryHandlerUsers(EntitlementService entitlements) : IQueryHandlerCqrs<GetEntitlementsQueryUsers, List<EntitlementViewContracts>>
{
    public Task<List<EntitlementViewContracts>> HandleAsync(GetEntitlementsQueryUsers query, CancellationToken ct)
    {
        var id = query.Id;
        return entitlements.GetEntitlementsAsync(id, ct);
    }
}
