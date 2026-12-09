using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Nexid.Common.Cqrs;
using Nexid.Common.Persistence.Providers;

namespace Nexid.Common.Persistence;

public static class TenantDatabaseExtensionsPersistence
{
    /// <summary>
    /// Registers the service DbContext on the engine selected by <c>Database:Provider</c> (own schema or table prefix,
    /// migrations history), a read-only context for query handlers (<c>[FromKeyedServices(DataSourcesCqrs.Read)]</c>; on
    /// the read connection string when configured), the platform hook and a health check. Each platform's
    /// <c>AddServiceDatabase</c> calls it and adds its own services.
    /// </summary>
    public static IServiceCollection AddTenantDatabase<TContext>(this IServiceCollection services, IConfiguration configuration, string schema,
        DatabasePlatformPersistence platform, Action<DbContextOptionsBuilder>? configure = null)
        where TContext : TenantScopedDbContextPersistence
    {
        ArgumentNullException.ThrowIfNull(platform);
        var section = configuration.GetSection(DatabaseOptionsProviders.Section);
        var database = new DatabaseOptionsProviders();
        platform.ApplyDefaults(database);
        section.Bind(database);
        services.AddOptions<DatabaseOptionsProviders>().Configure(platform.ApplyDefaults).Bind(section);
        services.TryAddSingleton(platform);

        var connectionString = configuration.GetConnectionString(database.ConnectionStringName)
            ?? throw new InvalidOperationException($"ConnectionStrings:{database.ConnectionStringName} is not configured.");
        var readConnectionString = configuration.GetConnectionString(database.ReadConnectionStringName);
        var serviceName = ServiceNameOf(typeof(TContext), platform.NamespacePrefix);

        services.AddDbContext<TContext>(o =>
        {
            o.UseNexidDatabase(database, connectionString, schema, serviceName);
            configure?.Invoke(o);
        });

        // Read side of CQRS: a no-tracking context, on the replica when one is configured.
        services.AddKeyedScoped<TContext>(DataSourcesCqrs.Read, (sp, _) =>
        {
            if (string.IsNullOrWhiteSpace(readConnectionString)) return sp.GetRequiredService<TContext>();
            var builder = new DbContextOptionsBuilder<TContext>();
            builder.UseApplicationServiceProvider(sp);
            builder.UseNexidDatabase(database, readConnectionString, schema, serviceName);
            builder.UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking);
            configure?.Invoke(builder);
            return ActivatorUtilities.CreateInstance<TContext>(sp, builder.Options);
        });
        foreach (var port in typeof(TContext).GetInterfaces().Where(IsPersistencePort))
            services.AddKeyedScoped(port, DataSourcesCqrs.Read, (sp, key) => sp.GetRequiredKeyedService<TContext>(key));

        services.AddHealthChecks().AddDbContextCheck<TContext>("database", tags: ["ready"]);
        return services;
    }

    /// <summary>The service's persistence port (e.g. IDirectoryDbContext), as opposed to EF/Data Protection interfaces.</summary>
    private static bool IsPersistencePort(Type type) =>
        type.Name.StartsWith('I')
        // Ports are named after their folder (IPasskeyDbContextAbstractions); the bare IXDbContext form is still accepted.
        && (type.Name.EndsWith("DbContext", StringComparison.Ordinal) || type.Name.EndsWith("DbContextAbstractions", StringComparison.Ordinal))
        && type.Namespace?.StartsWith("Nexid.", StringComparison.Ordinal) == true;

    /// <summary>
    /// "Directory" for Nexid.Directory.Infrastructure.Persistence.DirectoryDbContext, "Rbac" for
    /// Nexid.Authz.Rbac.Infrastructure.Persistence.RbacDbContext ({Service} in Database:MigrationsAssembly).
    /// </summary>
    internal static string ServiceNameOf(Type context, string namespacePrefix)
    {
        var ns = context.Namespace ?? "";
        var start = ns.StartsWith(namespacePrefix, StringComparison.Ordinal) ? namespacePrefix.Length : 0;
        var end = ns.IndexOf(".Infrastructure", StringComparison.Ordinal);
        return end > start ? ns[start..end] : context.Name.Replace("DbContext", "", StringComparison.Ordinal);
    }
}
