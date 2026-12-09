using Nexid.Auth.SharedKernel;

namespace Nexid.Auth;

/// <summary>Logical service names: used as token issuers ("nexid:{name}") and as keys under the Services configuration section.</summary>
public static class ServiceNames
{
    public const string Gateway = "gateway";

    // Sign-in orchestration and authentication methods (inbound)
    public const string Session = "session";
    public const string Password = "password";
    public const string Totp = "totp";
    public const string Passkey = "passkey";
    public const string Federation = "federation";
    public const string Ldap = "ldap";
    public const string Kerberos = "kerberos";
    public const string Biometric = "biometric";
    /// <summary>E-mail and SMS codes, push approval and e-mail magic links.</summary>
    public const string Otp = "otp";

    // Protocols served to applications (outbound)
    public const string AppRegistry = "appregistry";
    public const string Oidc = "oidc";
    public const string OAuth = "oauth";
    public const string Saml = "saml";
    public const string WsFederation = "wsfed";
    public const string LdapServer = "ldapserver";
    public const string Radius = "radius";
    public const string Scim = "scim";

    // Platform
    public const string Directory = "directory";
    public const string Tenant = "tenant";
    public const string Governance = "governance";
    public const string Audit = "audit";
    public const string Privacy = "privacy";

    // Authorization (src/Services/Authz.*): the decision point and one service per access-control model. They have their own
    // building blocks and service tokens, so they are not in All (no Nexid internal clients are registered for them).
    public const string AuthzDecision = "authz-decision";
    public const string AuthzRbac = "authz-rbac";
    public const string AuthzGroups = "authz-groups";
    public const string AuthzAbac = "authz-abac";
    public const string AuthzRebac = "authz-rebac";

    // Biometrics (src/Services/Bio.*): the subject registry and one service per modality. Unlike Authz they run on the
    // identity building blocks (context tokens, tenancy, event bus), so they are in All.
    public const string BioSubjects = "bio-subjects";
    public const string BioFace = "bio-face";
    public const string BioFingerprint = "bio-fingerprint";
    public const string BioPalmPrint = "bio-palm-print";
    public const string BioIris = "bio-iris";
    public const string BioRetina = "bio-retina";
    public const string BioFingerVein = "bio-finger-vein";
    public const string BioPalmVein = "bio-palm-vein";
    public const string BioHandGeometry = "bio-hand-geometry";
    public const string BioEar = "bio-ear";
    public const string BioGait = "bio-gait";

    /// <summary>The modality services, in display order.</summary>
    public static readonly IReadOnlyList<string> BioModalities =
        [BioFace, BioFingerprint, BioIris, BioPalmPrint, BioRetina, BioFingerVein, BioPalmVein, BioHandGeometry, BioEar, BioGait];

    public static readonly IReadOnlyList<string> Biometrics = [BioSubjects, .. BioModalities];

    public static readonly IReadOnlyList<string> Authorization = [AuthzDecision, AuthzRbac, AuthzGroups, AuthzAbac, AuthzRebac];

    public static readonly IReadOnlyList<string> All =
    [
        Gateway, Session, Password, Totp, Otp, Passkey, Federation, Ldap, Kerberos, AppRegistry, Oidc, OAuth, Saml, WsFederation, LdapServer,
        Radius, Scim, Directory, Tenant, Governance, Audit, Privacy, Biometric,
        BioSubjects, BioFace, BioFingerprint, BioPalmPrint, BioIris, BioRetina, BioFingerVein, BioPalmVein, BioHandGeometry, BioEar, BioGait,
    ];

    /// <summary>The protocol service (and deployable module) that serves applications of <paramref name="protocol"/>.</summary>
    public static string Of(AppProtocolDomain protocol) => protocol switch
    {
        AppProtocolDomain.Oidc => Oidc,
        AppProtocolDomain.OAuth => OAuth,
        AppProtocolDomain.Saml => Saml,
        AppProtocolDomain.WsFederation => WsFederation,
        AppProtocolDomain.Radius => Radius,
        AppProtocolDomain.Ldap => LdapServer,
        _ => throw new ArgumentOutOfRangeException(nameof(protocol), protocol, null),
    };

    /// <summary>Services that hold personal data and expose /internal/privacy/export/{userId}.</summary>
    public static readonly IReadOnlyList<string> PersonalDataHolders =
        [Directory, Session, Password, Totp, Otp, Passkey, Federation, OAuth, Saml, Governance, Audit, Biometric, BioSubjects,
         BioFace, BioFingerprint, BioPalmPrint, BioIris, BioRetina, BioFingerVein, BioPalmVein, BioHandGeometry, BioEar, BioGait];
}
