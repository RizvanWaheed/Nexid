using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Authz.Hosting;
using Nexid.Authz.Persistence;
using Nexid.Authz.Rebac.Application.Abstractions;
using Nexid.Authz.Rebac.Application.Services;
using Nexid.Authz.Rebac.Infrastructure.Persistence;

namespace Nexid.Authz.Rebac.Infrastructure;

public static class RebacInfrastructure
{
    public static IServiceCollection AddRebacInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddServiceDatabase<RebacDbContextPersistence>(configuration, RebacDbContextPersistence.SchemaName);
        services.AddScoped<IRebacDbContextAbstractions>(sp => sp.GetRequiredService<RebacDbContextPersistence>());
        services.AddRevisions<RebacDbContextPersistence>();
        services.AddOptions<RebacOptions>().Bind(configuration.GetSection(RebacOptions.Section));
        services.AddScoped<RebacSnapshotsServices>();
        services.AddScoped<RebacEngineServices>();
        services.AddHostedService<TupleHistoryCollector>();
        return services;
    }
}
