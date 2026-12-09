using Nexid.Auth;
using Nexid.Auth.Http;
using Nexid.Common.Deployment;
using Nexid.Gateway.Security;
using Yarp.ReverseProxy.Configuration;

namespace Nexid.Gateway.Routing;

/// <summary>
/// The public API surface: each path prefix belongs to exactly one microservice. Specific patterns carry a lower order
/// than the catch-all of the same prefix (e.g. app roles live in Directory, protocol settings in the protocol services,
/// the rest of /api/admin/apps in the App Registry).
/// </summary>
public static class ServiceRoutesRouting
{
    private const string Rest = "{**rest}";

    public static readonly IReadOnlyList<RouteSpecRouting> Table =
    [
        // Sign-in orchestration and sessions
        new($"/api/session/{Rest}", ServiceNames.Session, RateLimit: RateLimitPoliciesSecurity.Auth),
        new($"/api/account/sessions/{Rest}", ServiceNames.Session),
        new($"/api/admin/sessions/{Rest}", ServiceNames.Session),

        // Authentication-method services
        new($"/api/auth/password/{Rest}", ServiceNames.Password, RateLimit: RateLimitPoliciesSecurity.Auth),
        new($"/api/account/password/{Rest}", ServiceNames.Password, RateLimit: RateLimitPoliciesSecurity.Auth),
        new($"/api/admin/users/{{userId}}/password/{Rest}", ServiceNames.Password, Order: -10),
        new($"/api/auth/totp/{Rest}", ServiceNames.Totp, RateLimit: RateLimitPoliciesSecurity.Auth),
        new($"/api/account/mfa/{Rest}", ServiceNames.Totp, RateLimit: RateLimitPoliciesSecurity.Auth),
        // E-mail/SMS codes, push approval (incl. the phone app's signed device API) and e-mail magic links
        new($"/api/auth/otp/{Rest}", ServiceNames.Otp, RateLimit: RateLimitPoliciesSecurity.Auth),
        new($"/api/account/otp/{Rest}", ServiceNames.Otp, RateLimit: RateLimitPoliciesSecurity.Auth),
        new($"/api/auth/passkey/{Rest}", ServiceNames.Passkey, RateLimit: RateLimitPoliciesSecurity.Auth),
        new($"/api/account/passkeys/{Rest}", ServiceNames.Passkey),
        new($"/api/auth/external/{Rest}", ServiceNames.Federation, RateLimit: RateLimitPoliciesSecurity.Auth),
        new($"/api/account/external-logins/{Rest}", ServiceNames.Federation),
        new($"/api/admin/identity-providers/{Rest}", ServiceNames.Federation),
        new($"/api/admin/ldap/{Rest}", ServiceNames.Ldap),

        // Protocol services. OIDC owns the interactive OpenID Connect endpoints and discovery/JWKS; OAuth 2.0 owns the
        // back-channel token, introspection, revocation and device endpoints. Both sign with the same keys over one store.
        new("/connect/token", ServiceNames.OAuth, Order: -10, RateLimit: RateLimitPoliciesSecurity.Token),
        new("/connect/introspect", ServiceNames.OAuth, Order: -10, RateLimit: RateLimitPoliciesSecurity.Token),
        new("/connect/revoke", ServiceNames.OAuth, Order: -10, RateLimit: RateLimitPoliciesSecurity.Token),
        new("/connect/device", ServiceNames.OAuth, Order: -10, RateLimit: RateLimitPoliciesSecurity.Token),
        new("/connect/verify", ServiceNames.OAuth, Order: -10, RateLimit: RateLimitPoliciesSecurity.Auth),
        // RFC 7591 registration and RFC 7592 client configuration (anonymous, so rate-limited like sign-in).
        new("/connect/register", ServiceNames.OAuth, Order: -10, RateLimit: RateLimitPoliciesSecurity.Auth),
        new($"/connect/register/{Rest}", ServiceNames.OAuth, Order: -10, RateLimit: RateLimitPoliciesSecurity.Auth),
        // OpenID Connect CIBA: backchannel authentication requests from confidential clients (agents).
        new("/connect/ciba", ServiceNames.OAuth, Order: -10, RateLimit: RateLimitPoliciesSecurity.Auth),
        new($"/connect/{Rest}", ServiceNames.Oidc),
        // Consent screen of third-party OpenID Connect applications, and the user's connected applications
        new($"/api/auth/consent/{Rest}", ServiceNames.Oidc, RateLimit: RateLimitPoliciesSecurity.Auth),
        new($"/api/account/connected-apps/{Rest}", ServiceNames.Oidc),
        new($"/.well-known/{Rest}", ServiceNames.Oidc),
        new($"/saml/{Rest}", ServiceNames.Saml, RateLimit: RateLimitPoliciesSecurity.Auth),
        new($"/api/auth/saml/{Rest}", ServiceNames.Saml, RateLimit: RateLimitPoliciesSecurity.Auth),
        new($"/api/admin/saml/{Rest}", ServiceNames.Saml),
        new($"/wsfed/{Rest}", ServiceNames.WsFederation, RateLimit: RateLimitPoliciesSecurity.Auth),
        new($"/api/auth/kerberos/{Rest}", ServiceNames.Kerberos, RateLimit: RateLimitPoliciesSecurity.Auth),
        new($"/api/admin/kerberos/{Rest}", ServiceNames.Kerberos),
        new($"/scim/{Rest}", ServiceNames.Scim, RateLimit: RateLimitPoliciesSecurity.Api),
        new($"/api/admin/scim/{Rest}", ServiceNames.Scim),

        // Applications: the App Registry owns the application and its policy; each protocol service owns its settings.
        new("/api/onboarding/reference-client", ServiceNames.AppRegistry, Order: -10),
        new($"/api/admin/apps/{{appId}}/oauth/{Rest}", ServiceNames.OAuth, Order: -10),
        new($"/api/admin/api-resources/{Rest}", ServiceNames.OAuth),
        new($"/api/admin/oauth/{Rest}", ServiceNames.OAuth),
        // CIBA approvals answered in My Account, and the user's own user_code.
        new($"/api/account/agent-approvals/{Rest}", ServiceNames.OAuth, RateLimit: RateLimitPoliciesSecurity.Auth),
        // RFC 9728: metadata of Nexid's own APIs at their well-known location, and hosted copies for organisations' APIs.
        new($"/.well-known/oauth-protected-resource/{Rest}", ServiceNames.OAuth, Order: -10),
        new($"/api/oauth/protected-resources/{Rest}", ServiceNames.OAuth),
        new($"/api/admin/apps/{{appId}}/saml/{Rest}", ServiceNames.Saml, Order: -10),
        new($"/api/admin/apps/{{appId}}/wsfed/{Rest}", ServiceNames.WsFederation, Order: -10),
        new($"/api/admin/apps/{{appId}}/ldap/{Rest}", ServiceNames.LdapServer, Order: -10),
        new($"/api/admin/apps/{{appId}}/radius/{Rest}", ServiceNames.Radius, Order: -10),
        new($"/api/admin/apps/{{appId}}/roles/{Rest}", ServiceNames.Directory, Order: -10),
        new($"/api/admin/apps/{{appId}}/assignments", ServiceNames.Directory, Order: -10),
        new($"/api/admin/apps/{Rest}", ServiceNames.AppRegistry),

        // Directory
        new("/api/account/me", ServiceNames.Directory),
        new("/api/account/entitlements", ServiceNames.Directory),
        new("/api/account/catalog", ServiceNames.Directory),
        new($"/api/admin/users/{Rest}", ServiceNames.Directory),
        new($"/api/admin/groups/{Rest}", ServiceNames.Directory),

        // Tenancy and onboarding
        new("/api/auth/context", ServiceNames.Tenant),
        // Home-realm discovery: e-mail domain → the organisation's identity provider
        new("/api/auth/discover", ServiceNames.Tenant, RateLimit: RateLimitPoliciesSecurity.Auth),
        new("/api/onboarding/slug-available", ServiceNames.Tenant, Order: -5),
        new("/api/onboarding/regions", ServiceNames.Tenant, Order: -5),
        new($"/api/onboarding/{Rest}", ServiceNames.Tenant, RateLimit: RateLimitPoliciesSecurity.Signup),
        new($"/api/admin/tenant/{Rest}", ServiceNames.Tenant),

        // Governance
        new($"/api/account/access-requests/{Rest}", ServiceNames.Governance),
        new($"/api/account/approvals/{Rest}", ServiceNames.Governance),
        new($"/api/account/reviews/{Rest}", ServiceNames.Governance),
        new($"/api/admin/access-requests/{Rest}", ServiceNames.Governance),
        new($"/api/admin/reviews/{Rest}", ServiceNames.Governance),
        new($"/api/admin/reports/{Rest}", ServiceNames.Governance),

        // Audit and SIEM
        new($"/api/admin/audit/{Rest}", ServiceNames.Audit),
        new($"/api/admin/webhooks/{Rest}", ServiceNames.Audit),

        // Privacy
        new($"/api/account/privacy/{Rest}", ServiceNames.Privacy),
        new($"/api/admin/privacy/{Rest}", ServiceNames.Privacy),

        // Authorization (bearer tokens with audience nexid-authz; not cookie/CSRF based). The AuthZEN paths are the
        // standard ones; /internal/** of these services stays unreachable (InternalPathGuardMiddleware).
        new("/.well-known/authzen-configuration", ServiceNames.AuthzDecision, Order: -10),
        new($"/access/v1/{Rest}", ServiceNames.AuthzDecision, RateLimit: RateLimitPoliciesSecurity.Check),
        new($"/v1/decision/{Rest}", ServiceNames.AuthzDecision),
        new($"/v1/rbac/{Rest}", ServiceNames.AuthzRbac),
        new($"/v1/groups/{Rest}", ServiceNames.AuthzGroups),
        new($"/v1/abac/{Rest}", ServiceNames.AuthzAbac),
        new("/v1/rebac/check", ServiceNames.AuthzRebac, Order: -10, RateLimit: RateLimitPoliciesSecurity.Check),
        new($"/v1/rebac/{Rest}", ServiceNames.AuthzRebac),

        // Biometrics. Each modality service signs users in itself (/api/auth/biometric/<modality>/sign-in|mfa|identify);
        // the biometric service owns the policy (/api/auth/biometric/options) and self-service enrollment, which it relays.
        // The admin console talks to the registry and the modalities directly. /v1/biometrics/** is the machine API
        // (bearer tokens with audience nexid-biometrics), like the authorization API above.
        .. ServiceNames.BioModalities.Select(service => new RouteSpecRouting(
            $"/api/auth/biometric/{service["bio-".Length..]}/{Rest}", service, Order: -10, RateLimit: RateLimitPoliciesSecurity.Auth)),
        new($"/api/auth/biometric/{Rest}", ServiceNames.Biometric, RateLimit: RateLimitPoliciesSecurity.Auth),
        new($"/api/account/biometrics/{Rest}", ServiceNames.Biometric, RateLimit: RateLimitPoliciesSecurity.Auth),
        new($"/api/admin/biometrics/policy/{Rest}", ServiceNames.Biometric, Order: -10),
        new($"/api/admin/biometrics/subjects/{Rest}", ServiceNames.BioSubjects, Order: -10),
        new($"/v1/biometrics/subjects/{Rest}", ServiceNames.BioSubjects, Order: -10),
        new($"/v1/biometrics/modalities/{Rest}", ServiceNames.BioSubjects, Order: -10),
        .. ServiceNames.BioModalities.Select(service => new RouteSpecRouting($"/api/admin/biometrics/{service["bio-".Length..]}/{Rest}", service)),
        .. ServiceNames.BioModalities.Select(service => new RouteSpecRouting($"/v1/biometrics/{service["bio-".Length..]}/{Rest}", service)),
    ];

    /// <summary>Routes of the deployed modules only; the others answer 404 "not deployed" (<see cref="NotDeployed"/>).</summary>
    public static IReadOnlyList<RouteConfig> BuildRoutes(DeployedModulesDeployment modules) =>
        Table.Select((r, i) => (Spec: r, Index: i)).Where(x => modules.IsDeployed(x.Spec.Service)).Select(x => new RouteConfig
        {
            RouteId = $"{x.Spec.Service}-{x.Index:D2}",
            ClusterId = x.Spec.Service,
            Order = x.Spec.Order,
            RateLimiterPolicy = x.Spec.RateLimit ?? RateLimitPoliciesSecurity.Api,
            Match = new RouteMatch { Path = x.Spec.Path },
        }).ToList();

    public static IReadOnlyList<ClusterConfig> BuildClusters(IConfiguration configuration, DeployedModulesDeployment modules) =>
        Table.Select(r => r.Service).Distinct().Where(modules.IsDeployed).Select(service => new ClusterConfig
        {
            ClusterId = service,
            Destinations = new Dictionary<string, DestinationConfig>
            {
                // Swarm/K8s service VIP: replicas are load-balanced by the orchestrator.
                ["primary"] = new() { Address = ServiceClientRegistrationHttp.BaseAddress(configuration, service) },
            },
            HttpRequest = new Yarp.ReverseProxy.Forwarder.ForwarderRequestConfig { ActivityTimeout = TimeSpan.FromSeconds(100) },
        }).ToList();

    /// <summary>
    /// Path prefixes of modules that are not deployed. The gateway answers them with 404 and a problem naming the module,
    /// rather than 502 from a missing upstream. Routes of deployed modules always win (lower order).
    /// </summary>
    public static IReadOnlyList<RouteSpecRouting> NotDeployed(DeployedModulesDeployment modules) =>
        Table.Where(r => !modules.IsDeployed(r.Service)).ToList();
}
