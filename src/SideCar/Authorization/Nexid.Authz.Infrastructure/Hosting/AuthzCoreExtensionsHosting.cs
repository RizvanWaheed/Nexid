using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Nexid.Authz.Clients;
using Nexid.Authz.Contracts;
using Nexid.Common.Caching.Hosting;
using Nexid.Common.Cqrs;
using Nexid.Authz.Security;
using Nexid.Authz.Tenancy;
using Nexid.Common.Tenancy;
using Nexid.Common.Deployment;

namespace Nexid.Authz.Hosting;

public static class AuthzCoreExtensionsHosting
{
    /// <summary>
    /// Everything a service needs below the HTTP layer: tenant context, CQRS (handlers of the entry assembly and the
    /// Nexid assemblies it references), OpenTelemetry, internal tokens, health checks, a time provider and a distributed
    /// cache (the <c>Cache</c> section: Redis OSS, Valkey or Memcached, managed or self-hosted; <c>ConnectionStrings:Redis</c>
    /// still selects a self-hosted Redis; in-process otherwise).
    /// </summary>
    public static WebApplicationBuilder AddAuthzCore(this WebApplicationBuilder builder, string serviceName)
    {
        var services = builder.Services;
        var configuration = builder.Configuration;
        builder.AddAuthzTelemetry(serviceName);

        services.TryAddSingleton(TimeProvider.System);
        // Which authorization models run here (Nexid:Modules): the decision point skips the others, engines resolve no
        // group or role facts from a model that is not deployed.
        services.AddDeployedModules(configuration);
        services.AddSingleton(new ServiceIdentitySecurity(serviceName));
        services.AddScoped<ITenantContextTenancy, TenantContextTenancy>();
        services.AddScoped<ITenantScopeTenancy>(sp => sp.GetRequiredService<ITenantContextTenancy>());
        services.AddCqrs(System.Reflection.Assembly.GetEntryAssembly() ?? typeof(AuthzCoreExtensionsHosting).Assembly);
        services.AddOptions<InternalTokenOptionsSecurity>().Bind(configuration.GetSection(InternalTokenOptionsSecurity.Section));
        services.AddSingleton<InternalTokenServiceSecurity>();
        services.AddHealthChecks();
        services.AddMemoryCache();
        services.AddOptions<Persistence.EngineOptionsPersistence>().Bind(configuration.GetSection(Persistence.EngineOptionsPersistence.Section));
        // Tenant access-control profile (enabled models) from the decision point, for the model gate of the engines.
        services.AddServiceClient<TenantProfileClient, TenantProfileClient>(configuration, ServiceNames.Decision);

        // Shared cache (Cache section or ConnectionStrings:Redis), keys under nexid-authz: — read by the SDK and the OAuth service.
        services.AddNexidDistributedCache(configuration, CacheKeysContracts.InstanceName);
        return builder;
    }

    /// <summary>Revision writer and change log over the service's DbContext.</summary>
    public static IServiceCollection AddRevisions<TContext>(this IServiceCollection services) where TContext : Persistence.ServiceDbContextPersistence
    {
        services.AddScoped<Persistence.RevisionWriterPersistence<TContext>>();
        services.AddScoped<Persistence.IRevisionWriterPersistence>(sp => sp.GetRequiredService<Persistence.RevisionWriterPersistence<TContext>>());
        services.AddScoped<Persistence.IChangeLogPersistence>(sp => sp.GetRequiredService<Persistence.RevisionWriterPersistence<TContext>>());
        services.AddScoped<Persistence.SnapshotCachePersistence>();
        return services;
    }

    /// <summary>Clients for the subject facts (groups from Groups, roles from RBAC) used by other engines.</summary>
    public static IServiceCollection AddSubjectFacts(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddServiceClient<GroupsFactsClient, GroupsFactsClient>(configuration, ServiceNames.Groups);
        services.AddServiceClient<RolesFactsClient, RolesFactsClient>(configuration, ServiceNames.Rbac);
        services.AddScoped<ISubjectFactsClientContracts, SubjectFactsClient>();
        return services;
    }
}
