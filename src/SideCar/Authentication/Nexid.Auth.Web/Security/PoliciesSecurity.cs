namespace Nexid.Auth.Security;

public static class PoliciesSecurity
{
    /// <summary>Any browser request routed by the gateway (anonymous or signed in).</summary>
    public const string Edge = "edge";
    /// <summary>Browser request with a valid session.</summary>
    public const string User = "user";
    public const string TenantAdmin = "tenant-admin";
    public const string AdminOrAuditor = "admin-or-auditor";
    /// <summary>Service-to-service call.</summary>
    public const string Service = "service";
}
