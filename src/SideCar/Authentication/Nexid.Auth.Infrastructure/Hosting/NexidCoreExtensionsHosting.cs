using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Nexid.Auth.Clients;
using Nexid.Auth.Http;
using Nexid.Auth.Security;
using Nexid.Auth.Tenancy;
using Nexid.Common.Caching.Hosting;
using Nexid.Common.Tenancy;
using Nexid.Common.Deployment;

namespace Nexid.Auth.Hosting;

public static class NexidCoreExtensionsHosting
{
    /// <summary>Registrations shared by the gateway and every service: options, internal tokens, tenancy, service clients.</summary>
    public static WebApplicationBuilder AddNexidCore(this WebApplicationBuilder builder, string serviceName)
    {
        var services = builder.Services;
        var configuration = builder.Configuration;
        builder.AddNexidTelemetry(serviceName);

        // Which modules run in this installation (Nexid:Modules): calls to the others fail fast, features that need
        // them are hidden or refused.
        services.AddDeployedModules(configuration);
        services.Configure<NexidOptions>(configuration.GetSection(NexidOptions.Section));
        services.Configure<InternalTokenOptionsSecurity>(configuration.GetSection(InternalTokenOptionsSecurity.Section));
        services.PostConfigure<InternalTokenOptionsSecurity>(o => o.Service = serviceName);

        services.TryAddSingleton(TimeProvider.System);
        services.AddHttpContextAccessor();
        services.AddMemoryCache();
        // Shared cache from the Cache section (Redis OSS, Valkey or Memcached on AWS, Azure, Google Cloud, OCI or
        // self-hosted), or ConnectionStrings:Redis; in-process when neither is set.
        services.AddNexidDistributedCache(configuration);

        services.AddSingleton<InternalTokenServiceSecurity>();

        services.AddSingleton<IInternalTokenServiceSecurity>(sp => sp.GetRequiredService<InternalTokenServiceSecurity>());
        services.AddSingleton<AssertionIssuerSecurity>();
        services.AddSingleton<IAssertionIssuerSecurity>(sp => sp.GetRequiredService<AssertionIssuerSecurity>());
        services.AddSingleton<PendingTokenServiceSecurity>();
        services.AddSingleton<IPendingTokenServiceSecurity>(sp => sp.GetRequiredService<PendingTokenServiceSecurity>());
        services.AddTransient<ServiceTokenHandlerSecurity>();
        services.AddScoped<ITenantContextTenancy, TenantContextTenancy>();
        services.AddScoped<ITenantScopeTenancy>(sp => sp.GetRequiredService<ITenantContextTenancy>());

        services.AddServiceClient<TenantClient>(configuration, ServiceNames.Tenant);

        services.AddTransient<ITenantClientClientContracts>(sp => sp.GetRequiredService<TenantClient>());
        services.TryAddScoped<ITenantDirectoryTenancy>(sp => sp.GetRequiredService<TenantClient>());
        services.AddServiceClient<DirectoryClient>(configuration, ServiceNames.Directory);
        services.AddTransient<IDirectoryClientClientContracts>(sp => sp.GetRequiredService<DirectoryClient>());
        services.AddServiceClient<ProvisioningClient>(configuration, ServiceNames.Directory);
        services.AddTransient<IProvisioningClientClientContracts>(sp => sp.GetRequiredService<ProvisioningClient>());
        services.AddServiceClient<SessionClient>(configuration, ServiceNames.Session);
        services.AddTransient<ISessionClientClientContracts>(sp => sp.GetRequiredService<SessionClient>());
        services.AddServiceClient<PasswordClient>(configuration, ServiceNames.Password);
        services.AddTransient<IPasswordClientClientContracts>(sp => sp.GetRequiredService<PasswordClient>());
        services.AddServiceClient<LdapClient>(configuration, ServiceNames.Ldap);
        services.AddTransient<ILdapClientClientContracts>(sp => sp.GetRequiredService<LdapClient>());
        services.AddServiceClient<AppRegistryClient>(configuration, ServiceNames.AppRegistry);
        services.AddTransient<IAppRegistryClientClientContracts>(sp => sp.GetRequiredService<AppRegistryClient>());
        services.AddServiceClient<TotpClient>(configuration, ServiceNames.Totp);
        services.AddTransient<ITotpClientClientContracts>(sp => sp.GetRequiredService<TotpClient>());
        services.AddServiceClient<FederationClient>(configuration, ServiceNames.Federation);
        services.AddTransient<IFederationClientClientContracts>(sp => sp.GetRequiredService<FederationClient>());
        services.AddServiceClient<AuditClient>(configuration, ServiceNames.Audit);
        services.AddTransient<IAuditClientClientContracts>(sp => sp.GetRequiredService<AuditClient>());
        services.AddServiceClient<PrivacyClient>(configuration, ServiceNames.Privacy);
        services.AddTransient<IPrivacyClientClientContracts>(sp => sp.GetRequiredService<PrivacyClient>());
        services.AddInternalJsonClient(configuration);
        return builder;
    }
}
