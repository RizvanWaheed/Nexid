using Nexid.AppRegistry.Application.Services;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.AppRegistry.Application.Features.Internal.Applications;

/// <summary>Handles <see cref="CreateReferenceCommandApplications"/> (POST <c>/internal/applications/reference</c>: Create the tenant reference application).</summary>
public sealed class CreateReferenceCommandHandlerApplications(ApplicationCatalogServices catalog) : ICommandHandlerCqrs<CreateReferenceCommandApplications, ReferenceAppDtoContracts>
{
    public Task<ReferenceAppDtoContracts> HandleAsync(CreateReferenceCommandApplications command, CancellationToken ct)
    {
        var request = command.Request;
        return catalog.EnsureReferenceAppAsync(request, ct);
    }
}
