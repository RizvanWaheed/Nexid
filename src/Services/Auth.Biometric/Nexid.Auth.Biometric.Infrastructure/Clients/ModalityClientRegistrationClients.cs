using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Auth;
using Nexid.Auth.Http;
using Nexid.Auth.Security;
using Nexid.Auth.Biometric.Application.Abstractions;
using Nexid.Common.Deployment;

namespace Nexid.Auth.Biometric.Infrastructure.Clients;

public static class ModalityClientRegistrationClients
{
    /// <summary>
    /// One client per biometric service: module gate first, then the service token. No retries (captures are not
    /// idempotent) and a longer timeout than other internal calls (1:N search and multi-frame extraction).
    /// </summary>
    public static IServiceCollection AddModalityClients(this IServiceCollection services, IConfiguration configuration)
    {
        foreach (var service in ServiceNames.Biometrics)
        {
            services.AddHttpClient(ModalityClient.ClientName(service), c =>
                {
                    c.BaseAddress = new Uri(ServiceClientRegistrationHttp.BaseAddress(configuration, service));
                    c.Timeout = TimeSpan.FromSeconds(45);
                })
                .AddModuleGate(service)
                .AddHttpMessageHandler<ServiceTokenHandlerSecurity>();
        }
        services.AddScoped<IModalityClientAbstractions, ModalityClient>();
        return services;
    }
}
