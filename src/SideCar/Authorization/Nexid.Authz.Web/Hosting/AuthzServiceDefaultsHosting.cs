using Microsoft.AspNetCore.OpenApi;
using Nexid.Authz.SharedKernel;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Nexid.Authz.Contracts;
using Nexid.Authz.Security;
using Nexid.Common.Deployment;
using Nexid.Common.SharedKernel;

namespace Nexid.Authz.Hosting;

/// <summary>Host setup shared by every Authz service: core, authentication, problem details, JSON, OpenAPI, health.</summary>
public static class AuthzServiceDefaultsHosting
{
    public static WebApplicationBuilder AddAuthzService(this WebApplicationBuilder builder, string serviceName)
    {
        builder.AddAuthzCore(serviceName);
        var services = builder.Services;
        services.AddHttpContextAccessor();
        services.AddProblemDetails();
        services.AddExceptionHandler<AuthzExceptionHandlerHosting>();
        services.ConfigureHttpJsonOptions(o => AuthzJsonContracts.Configure(o.SerializerOptions));
        services.AddOpenApi(o => o.CreateSchemaReferenceId = SchemaReferenceId);
        services.AddAuthzAuthentication(builder.Configuration, builder.Environment);
        services.Configure<ForwardedHeadersOptions>(o =>
        {
            o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost;
            o.KnownIPNetworks.Clear();
            o.KnownProxies.Clear();
            o.ForwardLimit = 2;
        });
        return builder;
    }

    public static WebApplication UseAuthzService(this WebApplication app)
    {
        var auth = app.Services.GetRequiredService<IOptions<AuthzAuthenticationOptionsSecurity>>().Value;
        if (auth.DevelopmentMode && !app.Environment.IsDevelopment())
            app.Logger.LogError("Authz:Authentication:DevelopmentMode is set outside Development and is ignored.");
        else if (auth.DevelopmentMode)
            app.Logger.LogWarning("Development authentication is on: header-less requests act as an administrator of X-Authz-Tenant.");
        if (string.IsNullOrWhiteSpace(auth.Authority) && !app.Environment.IsDevelopment())
            throw new InvalidOperationException($"{AuthzAuthenticationOptionsSecurity.Section}:Authority (the Nexid issuer) is required.");
        var modules = app.Services.GetRequiredService<DeployedModulesDeployment>();
        if (!modules.Everything)
        {
            app.Logger.LogInformation("Deployed modules ({Key}): {Modules}", DeployedModulesDeployment.ConfigurationKey, modules);
            if (!modules.IsDeployed(ServiceNames.Host(ServiceNames.Groups)))
                app.Logger.LogInformation("The Groups service is not deployed: subjects have no groups; RBAC and ABAC evaluate direct assignments only.");
        }

        app.UseForwardedHeaders();
        app.UseExceptionHandler();
        app.UseStatusCodePages();
        app.UseAuthentication();
        app.UseAuthzTenant();
        app.UseAuthorization();

        app.MapOpenApi().AllowAnonymous();
        app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false }).AllowAnonymous();
        app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = r => r.Tags.Contains("ready") }).AllowAnonymous();
        return app;
    }

    /// <summary>OpenAPI schema ids use the published type name (<see cref="WireNames"/>), not the C# name with its folder suffix.</summary>
    private static string? SchemaReferenceId(System.Text.Json.Serialization.Metadata.JsonTypeInfo info)
    {
        var id = OpenApiOptions.CreateDefaultSchemaReferenceId(info);
        return id is not null && id == info.Type.Name ? WireNames.Of(info.Type) : id;
    }
}
