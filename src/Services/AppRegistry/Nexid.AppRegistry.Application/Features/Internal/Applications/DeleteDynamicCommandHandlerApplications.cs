using Nexid.AppRegistry.Application.Services;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.AppRegistry.Application.Features.Internal.Applications;

/// <summary>Handles <see cref="DeleteDynamicCommandApplications"/> (DELETE <c>/internal/applications/{id:guid}/dynamic</c>: Delete a self-registered application).</summary>
public sealed class DeleteDynamicCommandHandlerApplications(ApplicationCatalogServices catalog) : ICommandHandlerCqrs<DeleteDynamicCommandApplications, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(DeleteDynamicCommandApplications command, CancellationToken ct)
    {
        await catalog.DeleteDynamicAsync(command.Id, ct);
        return OutcomeCqrs.NoContent();
    }
}
