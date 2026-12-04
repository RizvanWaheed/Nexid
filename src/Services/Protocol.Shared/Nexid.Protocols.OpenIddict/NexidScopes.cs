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

    /// <summary>Authorization scopes an administrator can allow per client.</summary>
    public static readonly IReadOnlyList<string> ClientGrantable = [AuthzCheck, AuthzRead, AuthzAdmin, AuthzEntitlements];
}
