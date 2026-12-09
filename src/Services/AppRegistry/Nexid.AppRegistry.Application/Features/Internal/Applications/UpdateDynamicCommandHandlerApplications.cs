using Nexid.AppRegistry.Application.Services;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.AppRegistry.Application.Features.Internal.Applications;

/// <summary>Handles <see cref="UpdateDynamicCommandApplications"/> (PUT <c>/internal/applications/{id:guid}/dynamic</c>: Update a self-registered application).</summary>
public sealed class UpdateDynamicCommandHandlerApplications(ApplicationCatalogServices catalog) : ICommandHandlerCqrs<UpdateDynamicCommandApplications, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(UpdateDynamicCommandApplications command, CancellationToken ct)
    {
        await catalog.UpdateDynamicAsync(command.Id, command.Request, ct);
        return OutcomeCqrs.NoContent();
    }
}
