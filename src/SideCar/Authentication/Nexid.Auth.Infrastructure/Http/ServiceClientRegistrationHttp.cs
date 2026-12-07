using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Nexid.Common.Deployment;
using Nexid.Auth.Security;

namespace Nexid.Auth.Http;

public static class ServiceClientRegistrationHttp
{
    /// <summary>
    /// Typed client for another microservice; base address from Services:{name}; signed with a service token. A call to a
    /// module that is not deployed (Nexid:Modules) fails at once with ModuleNotDeployedExceptionDeployment.
    /// </summary>
    public static IHttpClientBuilder AddServiceClient<TClient>(this IServiceCollection services, IConfiguration configuration, string serviceName)
        where TClient : class
    {
        var builder = services.AddHttpClient<TClient>(c =>
        {
            c.BaseAddress = new Uri(BaseAddress(configuration, serviceName));
            c.Timeout = TimeSpan.FromSeconds(15);
        });
        builder.AddModuleGate(serviceName); // first: no token, no retries for a module that is not deployed
        builder.AddHttpMessageHandler<ServiceTokenHandlerSecurity>();
        builder.AddStandardResilienceHandler(o => o.Retry.DisableForUnsafeHttpMethods());
        return builder;
    }

    /// <summary>
    /// Base address of another service, first match wins:
    /// <c>Services:{name}</c> (explicit, Compose/Swarm overrides) ·
    /// <c>services:{name}:http:0</c> / <c>services:{name}:https:0</c> (injected by the Aspire AppHost's <c>WithReference</c>) ·
    /// <c>http://{name}:8080</c> (container DNS in Compose and Swarm).
    /// </summary>
    public static string BaseAddress(IConfiguration configuration, string serviceName) =>
        (NonEmpty(configuration[$"Services:{serviceName}"])
         ?? NonEmpty(configuration[$"services:{serviceName}:http:0"])
         ?? NonEmpty(configuration[$"services:{serviceName}:https:0"])
         ?? $"http://{serviceName}:8080").TrimEnd('/') + "/";

    private static string? NonEmpty(string? value) => string.IsNullOrWhiteSpace(value) ? null : value;
}
