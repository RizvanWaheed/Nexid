using Nexid.Authz;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Nexid.Authz.Security;
using Nexid.Common.Deployment;

namespace Nexid.Authz.Clients;

public static class ServiceClients
{
    /// <summary>
    /// Base address of another Authz service, first match wins: <c>Services:{name}</c> (explicit) ·
    /// <c>services:authz-{name}:http:0</c> / <c>https:0</c> (Aspire) · <c>http://authz-{name}:8080</c> (container DNS).
    /// </summary>
    public static string BaseAddress(IConfiguration configuration, string serviceName)
    {
        var host = ServiceNames.Host(serviceName);
        return (NonEmpty(configuration[$"Services:{serviceName}"])
                ?? NonEmpty(configuration[$"services:{host}:http:0"])
                ?? NonEmpty(configuration[$"services:{host}:https:0"])
                ?? $"http://{host}:8080").TrimEnd('/') + "/";
    }

    /// <summary>Typed client for another Authz service: internal token, tenant header, timeouts and retries.</summary>
    public static IHttpClientBuilder AddServiceClient<TClient, TImplementation>(this IServiceCollection services, IConfiguration configuration,
        string serviceName, TimeSpan? attemptTimeout = null)
        where TClient : class
        where TImplementation : class, TClient
    {
        services.AddTransient<ServiceTokenHandlerSecurity>();
        var builder = services.AddHttpClient<TClient, TImplementation>(c => c.BaseAddress = new Uri(BaseAddress(configuration, serviceName)))
            .AddModuleGate(ServiceNames.Host(serviceName)) // a model that is not deployed (Nexid:Modules) fails at once
            .AddHttpMessageHandler<ServiceTokenHandlerSecurity>();
        builder.AddStandardResilienceHandler(o =>
        {
            o.AttemptTimeout.Timeout = attemptTimeout ?? TimeSpan.FromSeconds(2);
            o.TotalRequestTimeout.Timeout = (attemptTimeout ?? TimeSpan.FromSeconds(2)) * 3;
            o.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(Math.Max(10, o.AttemptTimeout.Timeout.TotalSeconds * 2 + 1));
            // Check and facts calls are reads; retry them (POST bodies only carry the question).
            o.Retry.ShouldHandle = args => ValueTask.FromResult(HttpClientResiliencePredicates.IsTransient(args.Outcome));
            o.Retry.MaxRetryAttempts = 2;
        });
        return builder;
    }

    private static string? NonEmpty(string? value) => string.IsNullOrWhiteSpace(value) ? null : value;
}
