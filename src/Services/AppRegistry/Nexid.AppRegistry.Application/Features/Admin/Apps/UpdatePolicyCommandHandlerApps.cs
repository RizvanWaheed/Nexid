using Nexid.AppRegistry.Application.Abstractions;
using Nexid.AppRegistry.Application.Services;
using Nexid.Common.Cqrs;
using static Nexid.AppRegistry.Application.Features.Admin.AdminApplicationSupportAdmin;

namespace Nexid.AppRegistry.Application.Features.Admin.Apps;

/// <summary>Handles <see cref="UpdatePolicyCommandApps"/> (PUT <c>/api/admin/apps/{id:guid}/policy</c>: Update policy of app).</summary>
public sealed class UpdatePolicyCommandHandlerApps(IAppRegistryDbContextAbstractions db, ApplicationCatalogServices catalog) : ICommandHandlerCqrs<UpdatePolicyCommandApps, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(UpdatePolicyCommandApps command, CancellationToken ct)
    {
        var id = command.Id;
        var input = command.Input;
        await catalog.UpdatePolicyAsync(await Load(db, id, ct), input, ct);
        return OutcomeCqrs.NoContent();
    }
}
