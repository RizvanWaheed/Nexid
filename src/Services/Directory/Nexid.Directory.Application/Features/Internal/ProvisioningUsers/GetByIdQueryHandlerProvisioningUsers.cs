using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Services;

namespace Nexid.Directory.Application.Features.Internal.ProvisioningUsers;

/// <summary>Handles <see cref="GetByIdQueryProvisioningUsers"/> (GET <c>/internal/provisioning/users/{id:guid}</c>: Get user (SCIM)).</summary>
public sealed class GetByIdQueryHandlerProvisioningUsers(ProvisioningService svc) : IQueryHandlerCqrs<GetByIdQueryProvisioningUsers, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(GetByIdQueryProvisioningUsers query, CancellationToken ct)
    {
        var id = query.Id;
        return await svc.GetUserAsync(id, ct) is { } u ? OutcomeCqrs.Ok(u) : OutcomeCqrs.NotFound();
    }
}
