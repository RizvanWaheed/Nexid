using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Services;

namespace Nexid.Directory.Application.Features.Internal.ProvisioningGroups;

/// <summary>Handles <see cref="GetByIdQueryProvisioningGroups"/> (GET <c>/internal/provisioning/groups/{id:guid}</c>: Get group (SCIM)).</summary>
public sealed class GetByIdQueryHandlerProvisioningGroups(ProvisioningService svc) : IQueryHandlerCqrs<GetByIdQueryProvisioningGroups, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(GetByIdQueryProvisioningGroups query, CancellationToken ct)
    {
        var id = query.Id;
        return await svc.GetGroupAsync(id, ct) is { } gr ? OutcomeCqrs.Ok(gr) : OutcomeCqrs.NotFound();
    }
}
