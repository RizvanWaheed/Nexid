using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Common.Persistence;

namespace Nexid.Authz.Persistence;

public static class PersistenceServiceCollectionExtensionsPersistence
{
    /// <summary>
    /// Registers the service DbContext with the common persistence (<see cref="TenantDatabaseExtensionsPersistence.AddTenantDatabase{TContext}"/>:
    /// engine from <c>Database:Provider</c>, read-only context on <c>ConnectionStrings:AuthzRead</c> when configured, health
    /// check) with the authorization platform's defaults.
    /// </summary>
    public static IServiceCollection AddServiceDatabase<TContext>(this IServiceCollection services, IConfiguration configuration, string schema,
        Action<DbContextOptionsBuilder>? configure = null)
        where TContext : ServiceDbContextPersistence =>
        services.AddTenantDatabase<TContext>(configuration, schema, AuthzDatabasePlatformPersistence.Instance, configure);
}
