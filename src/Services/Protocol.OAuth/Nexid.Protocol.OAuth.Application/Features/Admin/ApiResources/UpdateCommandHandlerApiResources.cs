using Nexid.Common.Cqrs;
using Nexid.Protocol.OAuth.Application.Contracts;
using Nexid.Protocol.OAuth.Application.Services;

namespace Nexid.Protocol.OAuth.Application.Features.Admin.ApiResources;

/// <summary>Handles <see cref="UpdateCommandApiResources"/> (PUT <c>/api/admin/api-resources/{id:guid}</c>: Update an API resource).</summary>
public sealed class UpdateCommandHandlerApiResources(ApiResourceService resources) : ICommandHandlerCqrs<UpdateCommandApiResources, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(UpdateCommandApiResources command, CancellationToken ct)
    {
        return OutcomeCqrs.Ok(await resources.UpdateAsync(command.Id, command.Input, ct));
    }
}
