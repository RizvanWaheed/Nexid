using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace Nexid.AspNetCore.ResourceServer;

/// <summary>
/// <code>
/// builder.Services.AddNexidResourceServer(builder.Configuration);   // section Nexid:ResourceServer
/// app.UseAuthentication(); app.UseAuthorization();
/// app.MapNexidProtectedResourceMetadata();
/// app.MapPost("/mcp", …).RequireAuthorization(p => p.RequireScope("mcp:tools"));
/// </code>
/// </summary>
public static class ResourceServerExtensions
{
    public const string Scheme = JwtBearerDefaults.AuthenticationScheme;

    public static IServiceCollection AddNexidResourceServer(this IServiceCollection services, IConfiguration configuration, Action<NexidResourceServerOptions>? configure = null) =>
        services.AddNexidResourceServer(o =>
        {
            configuration.GetSection(NexidResourceServerOptions.Section).Bind(o);
            configure?.Invoke(o);
        });

    public static IServiceCollection AddNexidResourceServer(this IServiceCollection services, Action<NexidResourceServerOptions> configure)
    {
        services.AddOptions<NexidResourceServerOptions>()
            .Configure(configure)
            .Validate(o => Uri.TryCreate(o.Authority, UriKind.Absolute, out _), "Nexid:ResourceServer:Authority must be Nexid's issuer URL.")
            .Validate(o => ResourceIdentifier.Normalize(o.Resource) is not null,
                "Nexid:ResourceServer:Resource must be this API's resource identifier (absolute https URI without query or fragment).")
            .ValidateOnStart();

        services.AddAuthentication(Scheme).AddJwtBearer(Scheme, _ => { });
        services.AddOptions<JwtBearerOptions>(Scheme).Configure<IOptions<NexidResourceServerOptions>>((jwt, resourceOptions) =>
        {
            var o = resourceOptions.Value;
            var resource = ResourceIdentifier.Normalize(o.Resource) ?? o.Resource;
            jwt.Authority = o.Authority;
            jwt.RequireHttpsMetadata = o.RequireHttpsMetadata;
            jwt.MapInboundClaims = false;
            // RFC 8707: a token is for this API only if its audience is this API's identifier, exactly.
            jwt.TokenValidationParameters.ValidAudiences = resource == o.Resource ? [resource] : [resource, o.Resource];
            if (o.AccessTokensOnly) jwt.TokenValidationParameters.ValidTypes = ["at+jwt"];
            jwt.TokenValidationParameters.NameClaimType = "sub";
            jwt.Events = new JwtBearerEvents
            {
                // RFC 9728 §5.1: every 401 tells the client where this API's metadata is.
                OnChallenge = context =>
                {
                    context.HandleResponse();
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    context.Response.Headers.WWWAuthenticate = BearerChallenge.Unauthorized(ResourceIdentifier.MetadataUrl(resource), context.Error,
                        context.ErrorDescription);
                    return Task.CompletedTask;
                },
            };
        });

        services.AddAuthorization();
        // ScopeRequirement handles itself (ASP.NET Core's pass-through handler runs requirements that are handlers).
        services.AddSingleton<IAuthorizationMiddlewareResultHandler, ScopeChallengeResultHandler>();
        services.AddMemoryCache();
        services.AddHttpClient(ProtectedResourceMetadata.HttpClientName, c => c.Timeout = TimeSpan.FromSeconds(10));
        services.TryAddSingleton<ProtectedResourceMetadata>();
        return services;
    }

    /// <summary>Requires every one of the scopes; a token without them gets 403 <c>insufficient_scope</c> naming them.</summary>
    public static AuthorizationPolicyBuilder RequireScope(this AuthorizationPolicyBuilder policy, params string[] scopes) =>
        policy.AddAuthenticationSchemes(Scheme).RequireAuthenticatedUser().AddRequirements(new ScopeRequirement(scopes));

    /// <summary>
    /// Serves the RFC 9728 document at the well-known location derived from the identifier (for
    /// <c>https://mcp.contoso.com/mcp</c>: <c>/.well-known/oauth-protected-resource/mcp</c>), anonymously and cross-origin.
    /// </summary>
    public static IEndpointConventionBuilder MapNexidProtectedResourceMetadata(this IEndpointRouteBuilder endpoints)
    {
        var o = endpoints.ServiceProvider.GetRequiredService<IOptions<NexidResourceServerOptions>>().Value;
        var path = ResourceIdentifier.MetadataPath(ResourceIdentifier.Normalize(o.Resource) ?? o.Resource);
        return endpoints.MapGet(path, async (HttpContext http, ProtectedResourceMetadata metadata, CancellationToken ct) =>
        {
            http.Response.Headers.AccessControlAllowOrigin = "*";
            http.Response.Headers.CacheControl = "public, max-age=300";
            return Results.Json(await metadata.GetAsync(ct));
        }).AllowAnonymous();
    }
}
