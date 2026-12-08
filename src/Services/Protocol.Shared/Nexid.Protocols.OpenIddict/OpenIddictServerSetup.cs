using System.Security.Cryptography.X509Certificates;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Nexid.Auth;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Nexid.Protocols.OpenIddict;

/// <summary>
/// One authorization-server configuration for both protocol services. Every endpoint is declared in both so the discovery
/// document is complete; the gateway routes each endpoint to the service that implements it:
/// OIDC → authorize, userinfo, end-session, discovery, JWKS · OAuth 2.0 → token, introspection, revocation, device, verify.
/// </summary>
public static class OpenIddictServerSetup
{
    public static void AddNexidAuthorizationServer<TContext>(this WebApplicationBuilder builder) where TContext : DbContext
    {
        var nexid = builder.Configuration.GetSection(NexidOptions.Section).Get<NexidOptions>() ?? new NexidOptions();
        var signing = builder.Configuration.GetSection(SigningOptions.Section).Get<SigningOptions>() ?? new SigningOptions();
        var env = builder.Environment;

        builder.Services.AddOpenIddict()
            .AddCore(o => o.UseEntityFrameworkCore().UseDbContext<TContext>().ReplaceDefaultEntities<Guid>())
            .AddServer(o =>
            {
                o.SetIssuer(nexid.PublicOriginUri);
                o.SetAuthorizationEndpointUris("connect/authorize")
                    .SetTokenEndpointUris("connect/token")
                    .SetUserInfoEndpointUris("connect/userinfo")
                    .SetEndSessionEndpointUris("connect/endsession")
                    .SetIntrospectionEndpointUris("connect/introspect")
                    .SetRevocationEndpointUris("connect/revoke")
                    .SetDeviceAuthorizationEndpointUris("connect/device")
                    .SetEndUserVerificationEndpointUris("connect/verify");

                o.AllowAuthorizationCodeFlow().AllowRefreshTokenFlow().AllowClientCredentialsFlow().AllowDeviceAuthorizationFlow();
                o.RequireProofKeyForCodeExchange();

                o.RegisterScopes(Scopes.OpenId, Scopes.Profile, Scopes.Email, Scopes.Roles, Scopes.OfflineAccess, NexidScopes.Groups, NexidScopes.Tenant,
                    NexidScopes.AuthzCheck, NexidScopes.AuthzRead, NexidScopes.AuthzAdmin, NexidScopes.AuthzEntitlements,
                    NexidScopes.BiometricsRead, NexidScopes.BiometricsEnroll, NexidScopes.BiometricsVerify, NexidScopes.BiometricsIdentify, NexidScopes.BiometricsAdmin);
                o.RegisterClaims(Claims.Subject, Claims.Name, Claims.PreferredUsername, Claims.GivenName, Claims.FamilyName, Claims.Locale, Claims.Email,
                    Claims.EmailVerified, Claims.Role, Claims.AuthenticationTime, "groups", "tenant", "tenant_id", "sid", "amr");

                o.SetAuthorizationCodeLifetime(TimeSpan.FromMinutes(2))
                    .SetAccessTokenLifetime(TimeSpan.FromMinutes(15))
                    .SetIdentityTokenLifetime(TimeSpan.FromMinutes(15))
                    .SetRefreshTokenLifetime(TimeSpan.FromDays(14))
                    .SetDeviceCodeLifetime(TimeSpan.FromMinutes(10))
                    .SetUserCodeLifetime(TimeSpan.FromMinutes(10));

                // Resource servers validate JWT access tokens offline against the published JWKS.
                o.DisableAccessTokenEncryption();

                if (!string.IsNullOrEmpty(signing.SigningCertificatePath))
                {
                    o.AddSigningCertificate(X509CertificateLoader.LoadPkcs12FromFile(signing.SigningCertificatePath, signing.SigningCertificatePassword));
                    o.AddEncryptionCertificate(X509CertificateLoader.LoadPkcs12FromFile(
                        signing.EncryptionCertificatePath ?? signing.SigningCertificatePath,
                        signing.EncryptionCertificatePassword ?? signing.SigningCertificatePassword));
                }
                else if (env.IsDevelopment())
                {
                    // Development certificates live in the user certificate store: run one replica of each protocol service locally.
                    o.AddDevelopmentEncryptionCertificate().AddDevelopmentSigningCertificate();
                }
                else
                {
                    throw new InvalidOperationException($"{SigningOptions.Section}:SigningCertificatePath must be configured outside Development.");
                }

                o.UseAspNetCore()
                    .EnableAuthorizationEndpointPassthrough()
                    .EnableTokenEndpointPassthrough()
                    .EnableUserInfoEndpointPassthrough()
                    .EnableEndSessionEndpointPassthrough()
                    .EnableEndUserVerificationEndpointPassthrough()
                    .EnableStatusCodePagesIntegration()
                    // TLS terminates at the edge (NGINX → gateway); the gateway forwards X-Forwarded-Proto.
                    .DisableTransportSecurityRequirement();
            });
    }
}
