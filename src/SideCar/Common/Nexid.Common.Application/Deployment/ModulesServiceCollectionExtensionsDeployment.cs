using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Nexid.Common.Deployment;

public static class ModulesServiceCollectionExtensionsDeployment
{
    /// <summary>
    /// Registers <see cref="DeployedModulesDeployment"/> from <c>Nexid:Modules</c>. Refuses to start on a name that is
    /// not a module (a typing mistake would otherwise switch a module off silently).
    /// </summary>
    public static DeployedModulesDeployment AddDeployedModules(this IServiceCollection services, IConfiguration configuration)
    {
        var modules = DeployedModulesDeployment.From(configuration);
        if (modules.Unknown.Count > 0)
        {
            throw new InvalidOperationException(
                $"{DeployedModulesDeployment.ConfigurationKey}: unknown module(s) {string.Join(", ", modules.Unknown)}. Known: "
                + string.Join(", ", ModuleCatalogDeployment.All.Where(m => !m.IsCore).Select(m => m.Name))
                + $", {ModuleCatalogDeployment.AuthorizationGroup} (all authorization modules), {ModuleCatalogDeployment.BiometricsGroup} (all biometric modules), {ModuleCatalogDeployment.CoreOnly} (the core only), or * for everything.");
        }
        services.TryAddSingleton(modules);
        return modules;
    }

    /// <summary>Puts <see cref="ModuleGateHandlerDeployment"/> in front of an HTTP client that calls <paramref name="module"/>.</summary>
    public static IHttpClientBuilder AddModuleGate(this IHttpClientBuilder builder, string module) =>
        builder.AddHttpMessageHandler(sp => new ModuleGateHandlerDeployment(sp.GetService<DeployedModulesDeployment>() ?? DeployedModulesDeployment.All, module));
}
