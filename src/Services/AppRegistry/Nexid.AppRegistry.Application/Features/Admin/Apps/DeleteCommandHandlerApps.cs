using Nexid.AppRegistry.Application.Abstractions;
using Nexid.AppRegistry.Application.Services;
using Nexid.Common.Cqrs;
using static Nexid.AppRegistry.Application.Features.Admin.AdminApplicationSupportAdmin;

namespace Nexid.AppRegistry.Application.Features.Admin.Apps;

/// <summary>Handles <see cref="DeleteCommandApps"/> (DELETE <c>/api/admin/apps/{id:guid}</c>: Delete application).</summary>
public sealed class DeleteCommandHandlerApps(IAppRegistryDbContextAbstractions db, ApplicationCatalogServices catalog) : ICommandHandlerCqrs<DeleteCommandApps, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(DeleteCommandApps command, CancellationToken ct)
    {
        var id = command.Id;
        await catalog.DeleteAsync(await Load(db, id, ct), ct);
        return OutcomeCqrs.NoContent();
    }
}
