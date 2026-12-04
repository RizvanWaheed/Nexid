using Microsoft.AspNetCore.OpenApi;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Auth.Auditing;
using Nexid.Auth.SharedKernel;
using Nexid.Auth.Persistence;
using Nexid.Auth.Security;
using Nexid.Auth.Tenancy;
using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Hosting;

/// <summary>
/// Common host setup for every microservice: internal-token authentication (X-Nexid-Context), policies,
/// tenant context, problem details, JSON, OpenAPI, health checks and forwarded headers.
/// </summary>
public static class NexidServiceDefaultsHosting
{
    public const string InternalScheme = "internal";

    public static WebApplicationBuilder AddNexidServiceDefaults(this WebApplicationBuilder builder, string serviceName)
    {
        builder.AddNexidCore(serviceName);
        var services = builder.Services;

        services.AddProblemDetails();
        services.AddExceptionHandler<NexidExceptionHandlerHosting>();
        services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
        services.AddOpenApi(o => o.CreateSchemaReferenceId = SchemaReferenceId);
        services.AddHealthChecks();
        services.AddScoped<IAuditPublisherAuditing, AuditPublisherAuditing>();
        services.AddScoped<CurrentUserSecurity>();
        services.AddScoped<ICurrentUserSecurity>(sp => sp.GetRequiredService<CurrentUserSecurity>());
        services.AddSingleton<SecretProtectorPersistence>();
        services.AddSingleton<ISecretProtectorSecurity>(sp => sp.GetRequiredService<SecretProtectorPersistence>());

        // Services are only reachable inside the cluster network, behind the gateway.
        services.Configure<ForwardedHeadersOptions>(o =>
        {
            o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost;
            o.KnownIPNetworks.Clear();
            o.KnownProxies.Clear();
            o.ForwardLimit = 2;
        });

        services.AddAuthentication(InternalScheme)
            .AddJwtBearer(InternalScheme, o =>
            {
                o.MapInboundClaims = false;
                o.Events = new JwtBearerEvents
                {
                    OnMessageReceived = ctx =>
                    {
                        ctx.Token = ctx.Request.Headers[NexidHeadersSecurity.Context].FirstOrDefault();
                        return Task.CompletedTask;
                    },
                    // Browser identities (user/anon) are minted only by the gateway; factor and pending proofs never authenticate a request.
                    OnTokenValidated = ctx =>
                    {
                        var use = ctx.Principal?.FindFirst(NexidClaimsSecurity.Use)?.Value;
                        var issuer = ctx.SecurityToken?.Issuer;
                        var ok = use switch
                        {
                            TokenUsesSecurity.User or TokenUsesSecurity.Anonymous => issuer == TokenIssuersSecurity.For(ServiceNames.Gateway),
                            TokenUsesSecurity.Service => true,
                            _ => false,
                        };
                        if (!ok) ctx.Fail($"Context token of use '{use}' from '{issuer}' is not accepted.");
                        return Task.CompletedTask;
                    },
                };
            });
        services.AddOptions<JwtBearerOptions>(InternalScheme)
            .Configure<InternalTokenServiceSecurity>((o, tokens) => o.TokenValidationParameters = tokens.Parameters());

        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder(InternalScheme).RequireAuthenticatedUser().Build())
            .AddPolicy(PoliciesSecurity.Edge, p => p.AddAuthenticationSchemes(InternalScheme).RequireClaim(NexidClaimsSecurity.Use, TokenUsesSecurity.User, TokenUsesSecurity.Anonymous))
            .AddPolicy(PoliciesSecurity.User, p => p.AddAuthenticationSchemes(InternalScheme).RequireClaim(NexidClaimsSecurity.Use, TokenUsesSecurity.User))
            .AddPolicy(PoliciesSecurity.TenantAdmin, p => p.AddAuthenticationSchemes(InternalScheme)
                .RequireClaim(NexidClaimsSecurity.Use, TokenUsesSecurity.User).RequireClaim(NexidClaimsSecurity.AdminRole, nameof(AdminRoleDomain.TenantAdmin)))
            .AddPolicy(PoliciesSecurity.AdminOrAuditor, p => p.AddAuthenticationSchemes(InternalScheme)
                .RequireClaim(NexidClaimsSecurity.Use, TokenUsesSecurity.User).RequireClaim(NexidClaimsSecurity.AdminRole, nameof(AdminRoleDomain.TenantAdmin), nameof(AdminRoleDomain.Auditor)))
            .AddPolicy(PoliciesSecurity.Service, p => p.AddAuthenticationSchemes(InternalScheme).RequireClaim(NexidClaimsSecurity.Use, TokenUsesSecurity.Service));

        return builder;
    }

    public static WebApplication UseNexidServiceDefaults(this WebApplication app)
    {
        app.UseForwardedHeaders();
        app.UseExceptionHandler();
        app.UseAuthentication();
        app.UseMiddleware<TenantContextMiddlewareTenancy>();
        app.UseAuthorization();
        app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false }).AllowAnonymous();
        app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = c => c.Tags.Contains("ready") }).AllowAnonymous();
        app.MapOpenApi().AllowAnonymous();
        return app;
    }

    /// <summary>OpenAPI schema ids use the published type name (<see cref="WireNames"/>), not the C# name with its folder suffix.</summary>
    private static string? SchemaReferenceId(System.Text.Json.Serialization.Metadata.JsonTypeInfo info)
    {
        var id = OpenApiOptions.CreateDefaultSchemaReferenceId(info);
        return id is not null && id == info.Type.Name ? WireNames.Of(info.Type) : id;
    }
}
