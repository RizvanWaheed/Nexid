using Nexid.AppRegistry.Application.Contracts;
using Nexid.AppRegistry.Application.Services;
using Nexid.Auth;
using Nexid.Common.Cqrs;
using Nexid.Common.Deployment;
using Nexid.Common.SharedKernel;

namespace Nexid.AppRegistry.Application.Features.Admin.Apps;

/// <summary>Handles <see cref="CreateCommandApps"/> (POST <c>/api/admin/apps</c>: Register application).</summary>
public sealed class CreateCommandHandlerApps(ApplicationCatalogServices catalog, DeployedModulesDeployment modules) : ICommandHandlerCqrs<CreateCommandApps, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(CreateCommandApps command, CancellationToken ct)
    {
        var input = command.Input;
        // An application of a protocol this installation does not run could never sign anyone in (Nexid:Modules).
        var module = ServiceNames.Of(input.Protocol);
        if (!modules.IsDeployed(module))
        {
            throw new DomainValidationExceptionDomain($"The {module} module is not deployed, so {input.Protocol} applications cannot be registered.",
                new Dictionary<string, string[]> { ["protocol"] = [$"{module} is not deployed"] });
        }
        var created = await catalog.CreateAsync(input, ct);
        return OutcomeCqrs.Created($"/api/admin/apps/{created.Id}", new CreatedAppResponseContracts(created.Id));
    }
}
