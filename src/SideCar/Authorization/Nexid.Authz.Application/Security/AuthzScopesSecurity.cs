namespace Nexid.Authz.Security;

/// <summary>OAuth scopes and roles accepted on Nexid access tokens (audience <c>nexid-authz</c>).</summary>
public static class AuthzScopesSecurity
{
    /// <summary>Manage models, roles, groups, policies and tuples.</summary>
    public const string Admin = "authz.admin";
    /// <summary>Read configuration (auditors, UIs).</summary>
    public const string Read = "authz.read";
    /// <summary>Ask for decisions (policy enforcement points).</summary>
    public const string Check = "authz.check";

    /// <summary>Nexid role that implies <see cref="Admin"/> for interactive administrators.</summary>
    public const string AdminRole = "authz-admin";
}

/// <summary>Authorization policy names used by the endpoint groups.</summary>
public static class AuthzPoliciesSecurity
{
    public const string Admin = "authz:admin";
    public const string Read = "authz:read";
    public const string Check = "authz:check";
    public const string Internal = "authz:internal";
}

/// <summary>Claims and headers of the Authz trust model.</summary>
public static class AuthzClaimsSecurity
{
    /// <summary>Tenant claim on Nexid access tokens.</summary>
    public const string TenantId = "tenant_id";
    public const string Scope = "scope";
    public const string Role = "role";
    public const string Service = "svc";

    /// <summary>Header carrying the tenant on internal (service-to-service) calls.</summary>
    public const string TenantHeader = "X-Authz-Tenant";
}
