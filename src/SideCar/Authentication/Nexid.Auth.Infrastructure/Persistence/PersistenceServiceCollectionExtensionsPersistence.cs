using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Auth.Messaging;
using Nexid.Common.Persistence;

namespace Nexid.Auth.Persistence;

public static class PersistenceServiceCollectionExtensionsPersistence
{
    /// <summary>
    /// Registers the service DbContext with the common persistence (<see cref="TenantDatabaseExtensionsPersistence.AddTenantDatabase{TContext}"/>:
    /// engine from <c>Database:Provider</c>, read-only context on <c>ConnectionStrings:NexidRead</c> when configured, health
    /// check) plus the outbox publisher and the consumer of the event bus.
    /// </summary>
    public static IServiceCollection AddServiceDatabase<TContext>(this IServiceCollection services, IConfiguration configuration, string schema,
        Action<DbContextOptionsBuilder>? configure = null)
        where TContext : ServiceDbContextPersistence
    {
        services.AddTenantDatabase<TContext>(configuration, schema, AuthDatabasePlatformPersistence.Instance, configure);
        services.AddEventBus<TContext>();
        return services;
    }

    /// <summary>Per-service Data Protection key ring persisted in the service schema (shared by its replicas).</summary>
    public static IServiceCollection AddServiceDataProtection<TContext>(this IServiceCollection services, string serviceName)
        where TContext : ServiceDbContextPersistence
    {
        services.AddDataProtection().SetApplicationName("Nexid." + serviceName).PersistKeysToDbContext<TContext>();
        return services;
    }
}
