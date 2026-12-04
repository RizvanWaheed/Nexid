using Nexid.Common.Cqrs;
using Nexid.Auth.Security;
using Nexid.Directory.Application.Contracts;
using Nexid.Directory.Application.Services;

namespace Nexid.Directory.Application.Features.Account.Entitlements;

/// <summary>Handles <see cref="ListQueryEntitlements"/> (GET <c>/api/account/entitlements</c>: List my groups and roles).</summary>
public sealed class ListQueryHandlerEntitlements(ICurrentUserSecurity user, EntitlementService entitlements) : IQueryHandlerCqrs<ListQueryEntitlements, List<EntitlementViewContracts>>
{
    public Task<List<EntitlementViewContracts>> HandleAsync(ListQueryEntitlements query, CancellationToken ct)
    {
        return entitlements.GetEntitlementsAsync(user.UserId, ct);
    }
}
