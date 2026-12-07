namespace Nexid.Common.Deployment;

/// <summary>
/// First handler of every HTTP client that calls another Nexid service: when the target module is not deployed, it
/// throws <see cref="ModuleNotDeployedExceptionDeployment"/> before any network call, resilience retry or token minting.
/// </summary>
public sealed class ModuleGateHandlerDeployment(DeployedModulesDeployment modules, string module) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
        modules.IsDeployed(module)
            ? base.SendAsync(request, cancellationToken)
            : Task.FromException<HttpResponseMessage>(new ModuleNotDeployedExceptionDeployment(module));
}
