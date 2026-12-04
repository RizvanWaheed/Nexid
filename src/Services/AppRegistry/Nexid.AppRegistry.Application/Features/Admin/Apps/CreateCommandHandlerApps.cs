using Nexid.AppRegistry.Application.Contracts;
using Nexid.AppRegistry.Application.Services;
using Nexid.Common.Cqrs;

namespace Nexid.AppRegistry.Application.Features.Admin.Apps;

/// <summary>Handles <see cref="CreateCommandApps"/> (POST <c>/api/admin/apps</c>: Register application).</summary>
public sealed class CreateCommandHandlerApps(ApplicationCatalogServices catalog) : ICommandHandlerCqrs<CreateCommandApps, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(CreateCommandApps command, CancellationToken ct)
    {
        var input = command.Input;
        var created = await catalog.CreateAsync(input, ct);
        return OutcomeCqrs.Created($"/api/admin/apps/{created.Id}", new CreatedAppResponseContracts(created.Id));
    }
}
