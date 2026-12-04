using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Authz.Hosting;
using Nexid.Authz.Persistence;
using Nexid.Authz.Groups.Application.Abstractions;
using Nexid.Authz.Groups.Application.Services;
using Nexid.Authz.Groups.Infrastructure.Persistence;

namespace Nexid.Authz.Groups.Infrastructure;

public static class GroupsInfrastructure
{
    public static IServiceCollection AddGroupsInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddServiceDatabase<GroupsDbContextPersistence>(configuration, GroupsDbContextPersistence.SchemaName);
        services.AddScoped<IGroupsDbContextAbstractions>(sp => sp.GetRequiredService<GroupsDbContextPersistence>());
        services.AddRevisions<GroupsDbContextPersistence>();
        services.AddOptions<GroupsOptionsServices>().Bind(configuration.GetSection(GroupsOptionsServices.Section));
        services.AddScoped<GroupsSnapshotsServices>();
        services.AddScoped<GroupsEngineServices>();
        return services;
    }
}
