using Nexid.AppRegistry.Application.Abstractions;
using Nexid.AppRegistry.Application.Services;
using Nexid.Common.Cqrs;
using static Nexid.AppRegistry.Application.Features.Admin.AdminApplicationSupportAdmin;

namespace Nexid.AppRegistry.Application.Features.Admin.Apps;

/// <summary>Handles <see cref="UpdateCommandApps"/> (PUT <c>/api/admin/apps/{id:guid}</c>: Update app).</summary>
public sealed class UpdateCommandHandlerApps(IAppRegistryDbContextAbstractions db, ApplicationCatalogServices catalog) : ICommandHandlerCqrs<UpdateCommandApps, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(UpdateCommandApps command, CancellationToken ct)
    {
        var id = command.Id;
        var input = command.Input;
        await catalog.UpdateDetailsAsync(await Load(db, id, ct), input, ct);
        return OutcomeCqrs.NoContent();
    }
}
