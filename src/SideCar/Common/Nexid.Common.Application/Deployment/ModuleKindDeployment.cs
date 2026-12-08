namespace Nexid.Common.Deployment;

/// <summary>What a deployable module does. <see cref="Core"/> modules are always deployed; every other kind is optional.</summary>
public enum ModuleKindDeployment
{
    /// <summary>Always deployed: gateway, session, directory, tenant, app registry, password, audit.</summary>
    Core,

    /// <summary>A sign-in method beyond the password: TOTP, passkeys, social/OIDC federation, LDAP / AD, Kerberos.</summary>
    SignIn,

    /// <summary>A protocol served to applications: OIDC, OAuth 2.0, SAML, WS-Federation, LDAP server, RADIUS, SCIM.</summary>
    Protocol,

    /// <summary>An optional platform capability: governance (access requests, reviews), privacy (DSAR export and erasure).</summary>
    Platform,

    /// <summary>The authorization decision point or one of its access-control models.</summary>
    Authorization,
    /// <summary>Biometrics: the subject registry, one service per modality (face, fingerprint, iris…) and biometric sign-in.</summary>
    Biometrics,
}
