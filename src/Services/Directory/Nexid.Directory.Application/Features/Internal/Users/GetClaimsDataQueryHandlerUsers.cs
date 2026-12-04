using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Services;

namespace Nexid.Directory.Application.Features.Internal.Users;

/// <summary>Handles <see cref="GetClaimsDataQueryUsers"/> (GET <c>/internal/users/{id:guid}/claims-data</c>: Get claim source data of user).</summary>
public sealed class GetClaimsDataQueryHandlerUsers(EntitlementService entitlements) : IQueryHandlerCqrs<GetClaimsDataQueryUsers, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(GetClaimsDataQueryUsers query, CancellationToken ct)
    {
        var id = query.Id;
        var applicationId = query.ApplicationId;
        return await entitlements.GetClaimsDataAsync(id, applicationId, ct) is { } data ? OutcomeCqrs.Ok(data) : OutcomeCqrs.NotFound();
    }
}
