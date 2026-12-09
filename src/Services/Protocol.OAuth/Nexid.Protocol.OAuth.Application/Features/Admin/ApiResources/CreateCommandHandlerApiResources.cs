using Nexid.Common.Cqrs;
using Nexid.Protocol.OAuth.Application.Contracts;
using Nexid.Protocol.OAuth.Application.Services;

namespace Nexid.Protocol.OAuth.Application.Features.Admin.ApiResources;

/// <summary>Handles <see cref="CreateCommandApiResources"/> (POST <c>/api/admin/api-resources</c>: Add an API resource (RFC 8707)).</summary>
public sealed class CreateCommandHandlerApiResources(ApiResourceService resources) : ICommandHandlerCqrs<CreateCommandApiResources, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(CreateCommandApiResources command, CancellationToken ct)
    {
        var view = await resources.CreateAsync(command.Input, ct);
        return OutcomeCqrs.Created($"/api/admin/api-resources/{view.Id}", view);
    }
}
