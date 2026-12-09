using Nexid.Common.Cqrs;
using Nexid.Protocol.OAuth.Application.Contracts;
using Nexid.Protocol.OAuth.Application.Services;

namespace Nexid.Protocol.OAuth.Application.Features.Admin.ApiResources;

/// <summary>Handles <see cref="DeleteCommandApiResources"/> (DELETE <c>/api/admin/api-resources/{id:guid}</c>: Delete an API resource and remove it from applications).</summary>
public sealed class DeleteCommandHandlerApiResources(ApiResourceService resources) : ICommandHandlerCqrs<DeleteCommandApiResources, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(DeleteCommandApiResources command, CancellationToken ct)
    {
        await resources.DeleteAsync(command.Id, ct);
        return OutcomeCqrs.NoContent();
    }
}
