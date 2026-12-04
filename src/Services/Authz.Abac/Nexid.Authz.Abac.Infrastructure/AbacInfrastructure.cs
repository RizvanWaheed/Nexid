using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Authz.Abac.Application.Abstractions;
using Nexid.Authz.Abac.Application.Services;
using Nexid.Authz.Abac.Infrastructure.Persistence;
using Nexid.Authz.Hosting;
using Nexid.Authz.Persistence;

namespace Nexid.Authz.Abac.Infrastructure;

public static class AbacInfrastructure
{
    public static IServiceCollection AddAbacInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddServiceDatabase<AbacDbContextPersistence>(configuration, AbacDbContextPersistence.SchemaName);
        services.AddScoped<IAbacDbContextAbstractions>(sp => sp.GetRequiredService<AbacDbContextPersistence>());
        services.AddRevisions<AbacDbContextPersistence>();
        services.AddSubjectFacts(configuration);
        services.AddScoped<AbacSnapshotsServices>();
        services.AddScoped<AbacEngineServices>();
        return services;
    }
}
