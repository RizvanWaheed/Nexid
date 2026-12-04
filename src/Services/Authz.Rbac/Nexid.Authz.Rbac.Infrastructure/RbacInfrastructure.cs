using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Authz.Hosting;
using Nexid.Authz.Persistence;
using Nexid.Authz.Rbac.Application.Abstractions;
using Nexid.Authz.Rbac.Application.Services;
using Nexid.Authz.Rbac.Infrastructure.Persistence;

namespace Nexid.Authz.Rbac.Infrastructure;

public static class RbacInfrastructure
{
    public static IServiceCollection AddRbacInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddServiceDatabase<RbacDbContextPersistence>(configuration, RbacDbContextPersistence.SchemaName);
        services.AddScoped<IRbacDbContextAbstractions>(sp => sp.GetRequiredService<RbacDbContextPersistence>());
        services.AddRevisions<RbacDbContextPersistence>();
        services.AddSubjectFacts(configuration);
        services.AddScoped<RbacSnapshotsServices>();
        services.AddScoped<RbacEngineServices>();
        return services;
    }
}
