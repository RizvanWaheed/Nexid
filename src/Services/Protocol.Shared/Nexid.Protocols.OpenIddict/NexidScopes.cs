namespace Nexid.Protocols.OpenIddict;

public static class NexidScopes
{
    public const string Groups = "groups";
    public const string Tenant = "tenant";
    public const string StoreSchema = "oauth";

    // Authorization services (src/Services/Authz.*). Tokens with any of these scopes carry the audience AuthzResource.
    public const string AuthzCheck = "authz.check";
    public const string AuthzRead = "authz.read";
    public const string AuthzAdmin = "authz.admin";
    public const string AuthzResource = "nexid-authz";

    public static readonly IReadOnlyList<string> Authorization = [AuthzCheck, AuthzRead, AuthzAdmin];

    /// <summary>Asks for the tenant's entitlement claims (authz_*) in the token when its profile delivers them by token or cache.</summary>
    public const string AuthzEntitlements = "authz.entitlements";

    // Biometric services (src/Services/Bio.*, /v1/biometrics/**). Tokens with any of these scopes carry the audience BiometricsResource.
    public const string BiometricsRead = "biometrics.read";
    public const string BiometricsEnroll = "biometrics.enroll";
    public const string BiometricsVerify = "biometrics.verify";
    public const string BiometricsIdentify = "biometrics.identify";
    public const string BiometricsAdmin = "biometrics.admin";
    public const string BiometricsResource = "nexid-biometrics";

    public static readonly IReadOnlyList<string> Biometrics = [BiometricsRead, BiometricsEnroll, BiometricsVerify, BiometricsIdentify, BiometricsAdmin];

    /// <summary>API scopes (authorization and biometrics) an administrator can allow per client.</summary>
    /// <summary>
    /// Paths (under the public origin) that identify Nexid's own APIs as RFC 8707/9728 resources: the authorization API,
    /// AuthZEN and the biometric API. Kept equal to <c>NexidApiResource.All</c> of the OAuth service (a test checks it).
    /// </summary>
    public static readonly IReadOnlyList<string> ProtectedResourcePaths = ["/v1", "/access/v1", "/v1/biometrics"];

    /// <summary>OpenID Connect CIBA grant type: a client redeems an approved backchannel authentication request.</summary>
    public const string CibaGrantType = "urn:openid:params:grant-type:ciba";

    public static readonly IReadOnlyList<string> ClientGrantable =
        [AuthzCheck, AuthzRead, AuthzAdmin, AuthzEntitlements, BiometricsRead, BiometricsEnroll, BiometricsVerify, BiometricsIdentify, BiometricsAdmin];
}
