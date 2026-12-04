using Nexid.AppRegistry.Application.Abstractions;
using Nexid.AppRegistry.Application.Services;
using Nexid.Common.Cqrs;
using static Nexid.AppRegistry.Application.Features.Admin.AdminApplicationSupportAdmin;

namespace Nexid.AppRegistry.Application.Features.Admin.Apps;

/// <summary>Handles <see cref="UpdateClaimsCommandApps"/> (PUT <c>/api/admin/apps/{id:guid}/claims</c>: Update claims of app).</summary>
public sealed class UpdateClaimsCommandHandlerApps(IAppRegistryDbContextAbstractions db, ApplicationCatalogServices catalog) : ICommandHandlerCqrs<UpdateClaimsCommandApps, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(UpdateClaimsCommandApps command, CancellationToken ct)
    {
        var id = command.Id;
        var mappings = command.Mappings;
        await catalog.UpdateClaimsAsync(await Load(db, id, ct), mappings, ct);
        return OutcomeCqrs.NoContent();
    }
}
