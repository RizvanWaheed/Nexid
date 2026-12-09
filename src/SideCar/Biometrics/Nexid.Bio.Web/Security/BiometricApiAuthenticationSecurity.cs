using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Auth.Security;

namespace Nexid.Bio.Security;

/// <summary>
/// Bearer authentication of the biometric API for applications and back ends (client credentials or a user's token),
/// beside the internal context-token scheme every Nexid service has. Tokens must carry the audience
/// <c>nexid-biometrics</c> and a <c>tenant_id</c> claim, which is mapped to the tenant of the request.
/// </summary>
public static class BiometricApiAuthenticationSecurity
{
    public const string Scheme = "nexid-api";

    public static IServiceCollection AddBiometricApiAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        var options = configuration.GetSection(BiometricApiOptionsSecurity.Section).Get<BiometricApiOptionsSecurity>() ?? new BiometricApiOptionsSecurity();
        var authority = options.Authority ?? configuration["Nexid:PublicOrigin"];
        services.AddAuthentication().AddJwtBearer(Scheme, o =>
        {
            o.Authority = authority;
            o.Audience = options.Audience;
            o.RequireHttpsMetadata = options.RequireHttpsMetadata;
            o.MapInboundClaims = false;
            o.TokenValidationParameters.NameClaimType = "sub";
            if (authority is { Length: > 0 } && options.BackchannelAddress is { Length: > 0 } backchannel)
                o.BackchannelHttpHandler = new AuthorityRewriteHandlerSecurity(new Uri(authority), new Uri(backchannel)) { InnerHandler = new HttpClientHandler() };
            if (authority is { Length: > 0 })
                o.TokenValidationParameters.ValidAudiences = [options.Audience, ResourceMetadataChallengeSecurity.Identifier(authority)];
            o.Events = new JwtBearerEvents
            {
                // RFC 9728: a 401 tells the client where this API's metadata is.
                OnChallenge = context => authority is { Length: > 0 } ? ResourceMetadataChallengeSecurity.Write(context, authority) : Task.CompletedTask,
                // Nexid services read the tenant from "tid"; access tokens carry "tenant_id".
                OnTokenValidated = ctx =>
                {
                    if (ctx.Principal?.Identity is ClaimsIdentity identity && identity.FindFirst("tenant_id")?.Value is { } tenant && identity.FindFirst(NexidClaimsSecurity.TenantId) is null)
                        identity.AddClaim(new Claim(NexidClaimsSecurity.TenantId, tenant));
                    if (ctx.Principal?.FindFirst(NexidClaimsSecurity.TenantId) is null) ctx.Fail("The access token carries no tenant.");
                    return Task.CompletedTask;
                },
            };
        });
        services.AddAuthorizationBuilder()
            .AddPolicy(BiometricPoliciesSecurity.Read, p => Scoped(p, BiometricScopesSecurity.Read))
            .AddPolicy(BiometricPoliciesSecurity.Enroll, p => Scoped(p, BiometricScopesSecurity.Enroll))
            .AddPolicy(BiometricPoliciesSecurity.Verify, p => Scoped(p, BiometricScopesSecurity.Verify))
            .AddPolicy(BiometricPoliciesSecurity.Identify, p => Scoped(p, BiometricScopesSecurity.Identify))
            .AddPolicy(BiometricPoliciesSecurity.Admin, p => Scoped(p, BiometricScopesSecurity.Admin));
        return services;
    }

    /// <summary>Scopes as one space-separated <c>scope</c> claim, repeated <c>scope</c> claims or <c>scp</c> claims; admin includes all.</summary>
    public static bool HasScope(ClaimsPrincipal user, string scope) =>
        user.FindAll(c => c.Type is "scope" or "scp")
            .SelectMany(c => c.Value.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            .Any(s => s == scope || s == BiometricScopesSecurity.Admin);

    private static void Scoped(Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder policy, string scope) =>
        policy.AddAuthenticationSchemes(Scheme).RequireAuthenticatedUser().RequireAssertion(c => HasScope(c.User, scope));
}
