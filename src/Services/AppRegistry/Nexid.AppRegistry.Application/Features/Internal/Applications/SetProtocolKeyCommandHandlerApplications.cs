using Microsoft.EntityFrameworkCore;
using Nexid.AppRegistry.Application.Abstractions;
using Nexid.AppRegistry.Application.Services;
using Nexid.Common.Cqrs;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.AppRegistry.Application.Features.Internal.Applications;

/// <summary>Handles <see cref="SetProtocolKeyCommandApplications"/> (POST <c>/internal/applications/{id:guid}/protocol-key</c>: Register the protocol key of an application).</summary>
public sealed class SetProtocolKeyCommandHandlerApplications(IAppRegistryDbContextAbstractions db, ApplicationCatalogServices catalog) : ICommandHandlerCqrs<SetProtocolKeyCommandApplications, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(SetProtocolKeyCommandApplications command, CancellationToken ct)
    {
        var id = command.Id;
        var request = command.Request;
        var a = await db.Apps.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundExceptionDomain("Application");
        await catalog.SetProtocolKeyAsync(a, request, ct);
        return OutcomeCqrs.NoContent();
    }
}
