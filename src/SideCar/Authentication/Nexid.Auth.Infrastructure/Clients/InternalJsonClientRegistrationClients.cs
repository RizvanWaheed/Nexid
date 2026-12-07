using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Auth.Http;
using Nexid.Auth.Security;
using Nexid.Common.Deployment;

namespace Nexid.Auth.Clients;

public static class InternalJsonClientRegistrationClients
{
    public static IServiceCollection AddInternalJsonClient(this IServiceCollection services, IConfiguration configuration)
    {
        foreach (var service in ServiceNames.All)
        {
            services.AddHttpClient(InternalJsonClient.ClientName(service), c =>
                {
                    c.BaseAddress = new Uri(ServiceClientRegistrationHttp.BaseAddress(configuration, service));
                    c.Timeout = TimeSpan.FromSeconds(20);
                })
                .AddModuleGate(service)
                .AddHttpMessageHandler<ServiceTokenHandlerSecurity>();
        }
        services.AddTransient<InternalJsonClient>();
        services.AddTransient<IInternalJsonClientClientContracts>(sp => sp.GetRequiredService<InternalJsonClient>());
        return services;
    }
}
