using Nexid.AppRegistry.Application.Services;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.AppRegistry.Application.Features.Internal.Applications;

/// <summary>Handles <see cref="CreateDynamicCommandApplications"/> (POST <c>/internal/applications/dynamic</c>: Create the application of a self-registered client).</summary>
public sealed class CreateDynamicCommandHandlerApplications(ApplicationCatalogServices catalog) : ICommandHandlerCqrs<CreateDynamicCommandApplications, DynamicAppDtoContracts>
{
    public Task<DynamicAppDtoContracts> HandleAsync(CreateDynamicCommandApplications command, CancellationToken ct) => catalog.CreateDynamicAsync(command.Request, ct);
}
