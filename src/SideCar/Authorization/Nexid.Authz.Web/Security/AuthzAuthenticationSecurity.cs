using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Nexid.Authz.Tenancy;

namespace Nexid.Authz.Security;

/// <summary>
/// Three ways in, chosen per request by a policy scheme:
/// <list type="bullet">
/// <item><c>nexid</c>: a Nexid access token (JWT, audience <c>nexid-authz</c>) — administrators and enforcement points;</item>
/// <item><c>internal</c>: an Authz internal token (HS256, issuer <c>nexid-authz-internal</c>) — service to service;</item>
/// <item><c>development</c>: no token at all, Development environment with <c>DevelopmentMode</c> on.</item>
/// </list>
/// </summary>
public static class AuthzAuthenticationSecurity
{
    public const string Selector = "authz";
    public const string NexidScheme = "nexid";
    public const string InternalScheme = "internal";
    public const string DevelopmentScheme = "development";

    public static IServiceCollection AddAuthzAuthentication(this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        var options = configuration.GetSection(AuthzAuthenticationOptionsSecurity.Section).Get<AuthzAuthenticationOptionsSecurity>() ?? new AuthzAuthenticationOptionsSecurity();
        services.AddOptions<AuthzAuthenticationOptionsSecurity>().Bind(configuration.GetSection(AuthzAuthenticationOptionsSecurity.Section));
        var development = options.DevelopmentMode && environment.IsDevelopment();

        services.AddAuthentication(Selector)
            .AddPolicyScheme(Selector, "Nexid or internal token", o => o.ForwardDefaultSelector = http =>
            {
                var header = http.Request.Headers.Authorization.ToString();
                if (header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                {
                    var token = header["Bearer ".Length..].Trim();
                    try
                    {
                        if (new JsonWebToken(token).Issuer == InternalTokenOptionsSecurity.Issuer) return InternalScheme;
                    }
                    catch (ArgumentException)
                    {
                        // Not a JWT: let the Nexid handler reject it.
                    }
                    return NexidScheme;
                }
                return development ? DevelopmentScheme : NexidScheme;
            })
            .AddJwtBearer(NexidScheme, o =>
            {
                o.Authority = options.Authority;
                o.Audience = options.Audience;
                o.RequireHttpsMetadata = options.RequireHttpsMetadata;
                if (options.Authority is { Length: > 0 } authority && options.BackchannelAddress is { Length: > 0 } backchannel)
                    o.BackchannelHttpHandler = new AuthorityRewriteHandlerSecurity(new Uri(authority), new Uri(backchannel)) { InnerHandler = new HttpClientHandler() };
                o.MapInboundClaims = false;
                o.TokenValidationParameters.NameClaimType = "sub";
                o.TokenValidationParameters.RoleClaimType = AuthzClaimsSecurity.Role;
                if (options.Authority is { Length: > 0 } issuer)
                {
                    // RFC 8707: tokens bound to this API with resource=<origin>/v1 (or /access/v1) carry that URL as their
                    // audience; tokens without resource indicators keep nexid-authz.
                    o.TokenValidationParameters.ValidAudiences = [options.Audience, .. ResourceMetadataChallengeSecurity.ResourceIdentifiers(issuer)];
                    // RFC 9728: a 401 tells the client where this API's metadata is.
                    o.Events = new JwtBearerEvents { OnChallenge = context => ResourceMetadataChallengeSecurity.Write(context, issuer) };
                }
            })
            .AddJwtBearer(InternalScheme, o => o.MapInboundClaims = false)
            .AddScheme<AuthenticationSchemeOptions, DevelopmentAuthenticationHandlerSecurity>(DevelopmentScheme, _ => { });

        services.AddOptions<JwtBearerOptions>(InternalScheme)
            .Configure<InternalTokenServiceSecurity>((o, tokens) => o.TokenValidationParameters = tokens.ValidationParameters());

        services.AddAuthorizationBuilder()
            .AddPolicy(AuthzPoliciesSecurity.Admin, p => p.RequireAuthenticatedUser().RequireAssertion(c => IsAdmin(c.User)))
            .AddPolicy(AuthzPoliciesSecurity.Read, p => p.RequireAuthenticatedUser().RequireAssertion(c => IsAdmin(c.User) || HasScope(c.User, AuthzScopesSecurity.Read)))
            .AddPolicy(AuthzPoliciesSecurity.Check, p => p.RequireAuthenticatedUser().RequireAssertion(c => IsAdmin(c.User) || HasScope(c.User, AuthzScopesSecurity.Check)))
            .AddPolicy(AuthzPoliciesSecurity.Internal, p => p.RequireAuthenticatedUser().RequireAssertion(c => IsService(c.User)));

        services.AddScoped<ICallerSecurity, CurrentCallerSecurity>();
        return services;
    }

    public static bool IsService(ClaimsPrincipal user) => user.FindFirst(AuthzClaimsSecurity.Service) is not null;

    public static bool IsAdmin(ClaimsPrincipal user) =>
        IsService(user) || HasScope(user, AuthzScopesSecurity.Admin) || user.HasClaim(AuthzClaimsSecurity.Role, AuthzScopesSecurity.AdminRole);

    /// <summary>Scopes as one space-separated <c>scope</c> claim, repeated <c>scope</c> claims or <c>scp</c> claims.</summary>
    public static bool HasScope(ClaimsPrincipal user, string scope) =>
        user.FindAll(c => c.Type is AuthzClaimsSecurity.Scope or "scp")
            .Any(c => c.Value.Split(' ', StringSplitOptions.RemoveEmptyEntries).Contains(scope, StringComparer.Ordinal));

    /// <summary>Sets the tenant of the request: tenant_id claim, or the tenant header for internal and development calls.</summary>
    public static IApplicationBuilder UseAuthzTenant(this IApplicationBuilder app) => app.Use(async (http, next) =>
    {
        var user = http.User;
        if (user.Identity?.IsAuthenticated == true)
        {
            var fromHeader = IsService(user) || user.Identity.AuthenticationType == DevelopmentScheme;
            var raw = fromHeader ? http.Request.Headers[AuthzClaimsSecurity.TenantHeader].FirstOrDefault() : user.FindFirst(AuthzClaimsSecurity.TenantId)?.Value;
            if (Guid.TryParse(raw, out var tenant) && tenant != Guid.Empty)
                http.RequestServices.GetRequiredService<ITenantContextTenancy>().Set(tenant);
        }
        await next();
    });
}

/// <summary>Development only: authenticates header-less requests as an administrator (see <see cref="AuthzAuthenticationOptionsSecurity.DevelopmentMode"/>).</summary>
public sealed class DevelopmentAuthenticationHandlerSecurity(
    IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder, IHostEnvironment environment)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!environment.IsDevelopment()) return Task.FromResult(AuthenticateResult.Fail("Development authentication is disabled."));
        var identity = new ClaimsIdentity(
            [new Claim("sub", "developer"), new Claim(AuthzClaimsSecurity.Scope, $"{AuthzScopesSecurity.Admin} {AuthzScopesSecurity.Check} {AuthzScopesSecurity.Read}")],
            AuthzAuthenticationSecurity.DevelopmentScheme);
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name)));
    }
}

/// <summary><see cref="ICallerSecurity"/> from the request principal.</summary>
public sealed class CurrentCallerSecurity(Microsoft.AspNetCore.Http.IHttpContextAccessor accessor) : ICallerSecurity
{
    public string Id
    {
        get
        {
            var user = accessor.HttpContext?.User;
            if (user is null) return "system";
            if (user.FindFirst(AuthzClaimsSecurity.Service)?.Value is { } svc) return $"service:{svc}";
            var sub = user.FindFirst("sub")?.Value;
            var client = user.FindFirst("client_id")?.Value ?? user.FindFirst("azp")?.Value;
            if (client is not null && (sub is null || sub == client)) return $"client:{client}";
            return sub is not null ? $"user:{sub}" : "anonymous";
        }
    }

    public bool IsService => accessor.HttpContext?.User is { } u && AuthzAuthenticationSecurity.IsService(u);
}

/// <summary>Sends discovery and JWKS requests for the public issuer host to an internal address (same path and query).</summary>
public sealed class AuthorityRewriteHandlerSecurity(Uri authority, Uri backchannel) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        if (request.RequestUri is { } uri && Uri.Compare(uri, authority, UriComponents.SchemeAndServer, UriFormat.Unescaped, StringComparison.OrdinalIgnoreCase) == 0)
            request.RequestUri = new UriBuilder(uri) { Scheme = backchannel.Scheme, Host = backchannel.Host, Port = backchannel.Port }.Uri;
        return base.SendAsync(request, ct);
    }
}
