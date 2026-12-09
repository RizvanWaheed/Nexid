namespace Nexid.Common.Deployment;

/// <summary>
/// Every deployable module of Nexid. The names are the service names (<c>Nexid.Auth.ServiceNames</c>, and
/// <c>authz-{model}</c> for authorization); the architecture tests and <c>scripts/verify-orchestration.py</c> keep this
/// list, the AppHost, the Compose profiles and the Swarm stack in step.
/// </summary>
public static class ModuleCatalogDeployment
{
    /// <summary>Selects every authorization module at once (<c>Nexid:Modules=authz</c>, <c>--profile authz</c>).</summary>
    public const string AuthorizationGroup = "authz";

    /// <summary>Selects every biometric module at once (<c>Nexid:Modules=biometrics</c>, <c>--profile biometrics</c>).</summary>
    public const string BiometricsGroup = "biometrics";

    /// <summary>The core alone, no optional module (<c>Nexid:Modules=core</c>).</summary>
    public const string CoreOnly = "core";

    /// <summary>The decision point that every access-control model needs.</summary>
    public const string AuthorizationDecision = "authz-decision";

    private static readonly string[] None = [];
    private static readonly string[] Decision = [AuthorizationDecision];

    /// <summary>The registry of biometric subjects that every modality and biometric sign-in needs.</summary>
    public const string BiometricSubjects = "bio-subjects";

    private static readonly string[] Subjects = [BiometricSubjects];

    public static readonly IReadOnlyList<ModuleDeployment> All =
    [
        new("gateway", ModuleKindDeployment.Core, "Gateway (public entry point, admin console)", None),
        new("session", ModuleKindDeployment.Core, "Sessions and sign-in orchestration", None),
        new("directory", ModuleKindDeployment.Core, "Users, groups, application roles", None),
        new("tenant", ModuleKindDeployment.Core, "Tenants, settings, branding", None),
        new("appregistry", ModuleKindDeployment.Core, "Applications and their sign-in policy", None),
        new("password", ModuleKindDeployment.Core, "Passwords (user creation, tenant bootstrap)", None),
        new("audit", ModuleKindDeployment.Core, "Audit log and SIEM webhooks", None),

        new("totp", ModuleKindDeployment.SignIn, "Authenticator apps (TOTP) and recovery codes: MFA", None),
        new("otp", ModuleKindDeployment.SignIn, "E-mail and SMS codes and push approval (MFA); e-mail magic links and codes (passwordless)", None),
        new("passkey", ModuleKindDeployment.SignIn, "Passkeys (WebAuthn)", None),
        new("federation", ModuleKindDeployment.SignIn, "Social and OpenID Connect identity providers", None),
        new("ldap", ModuleKindDeployment.SignIn, "LDAP / Active Directory sign-in and synchronisation", None),
        new("kerberos", ModuleKindDeployment.SignIn, "Windows sign-in (Kerberos / SPNEGO)", None),

        new("oauth", ModuleKindDeployment.Protocol, "OAuth 2.0: tokens, client credentials, device flow, introspection", None),
        new("oidc", ModuleKindDeployment.Protocol, "OpenID Connect provider", ["oauth"]),
        new("saml", ModuleKindDeployment.Protocol, "SAML 2.0 identity provider and SAML federation", None),
        new("wsfed", ModuleKindDeployment.Protocol, "WS-Federation passive STS", None),
        new("ldapserver", ModuleKindDeployment.Protocol, "LDAP server for applications", None),
        new("radius", ModuleKindDeployment.Protocol, "RADIUS server (VPN, Wi-Fi, network devices)", None),
        new("scim", ModuleKindDeployment.Protocol, "SCIM 2.0 provisioning", None),

        new("governance", ModuleKindDeployment.Platform, "Access requests, access reviews, compliance reports", None),
        new("privacy", ModuleKindDeployment.Platform, "Data-subject requests: export and erasure", None),

        new(AuthorizationDecision, ModuleKindDeployment.Authorization, "Authorization decision point (AuthZEN)", None),
        new("authz-rbac", ModuleKindDeployment.Authorization, "Role-based access control (RBAC)", Decision),
        new("authz-groups", ModuleKindDeployment.Authorization, "Groups: static, rule-based, permit/deny grants", Decision),
        new("authz-abac", ModuleKindDeployment.Authorization, "Attribute-based access control (ABAC, NAEL)", Decision),
        new("authz-rebac", ModuleKindDeployment.Authorization, "Relationship-based access control (ReBAC, Zanzibar)", Decision),
        new(BiometricSubjects, ModuleKindDeployment.Biometrics, "Biometric subjects: the people whose biometrics are enrolled", None),
        new("biometric", ModuleKindDeployment.Biometrics, "Biometric sign-in (1:1, MFA, identify-only) and self-service enrollment", Subjects),
        new("bio-face", ModuleKindDeployment.Biometrics, "Face recognition with passive liveness", Subjects),
        new("bio-fingerprint", ModuleKindDeployment.Biometrics, "Fingerprint matching (minutiae)", Subjects),
        new("bio-iris", ModuleKindDeployment.Biometrics, "Iris recognition", Subjects),
        new("bio-palm-print", ModuleKindDeployment.Biometrics, "Palm print recognition", Subjects),
        new("bio-retina", ModuleKindDeployment.Biometrics, "Retina recognition", Subjects),
        new("bio-finger-vein", ModuleKindDeployment.Biometrics, "Finger vein recognition", Subjects),
        new("bio-palm-vein", ModuleKindDeployment.Biometrics, "Palm vein recognition", Subjects),
        new("bio-hand-geometry", ModuleKindDeployment.Biometrics, "Hand geometry recognition", Subjects),
        new("bio-ear", ModuleKindDeployment.Biometrics, "Ear recognition", Subjects),
        new("bio-gait", ModuleKindDeployment.Biometrics, "Gait recognition (video)", Subjects),
    ];

    /// <summary>
    /// Names in <c>Nexid:Modules</c> that are not modules: the database profiles of docker-compose.yml. They select no
    /// module, so <c>COMPOSE_PROFILES=postgres</c> passed as <c>Nexid:Modules</c> means the core only, as in Compose.
    /// </summary>
    public static readonly IReadOnlySet<string> IgnoredNames =
        new HashSet<string>(["postgres", "sqlserver", "oracle", "mysql"], StringComparer.Ordinal);

    private static readonly Dictionary<string, ModuleDeployment> ByName = All.ToDictionary(m => m.Name, StringComparer.Ordinal);

    public static ModuleDeployment? Find(string name) => ByName.GetValueOrDefault(name);

    public static IEnumerable<ModuleDeployment> Core => All.Where(m => m.IsCore);
}
