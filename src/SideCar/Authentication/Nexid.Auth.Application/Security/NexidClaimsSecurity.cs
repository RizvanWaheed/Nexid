namespace Nexid.Auth.Security;

/// <summary>Claim types used in internal tokens.</summary>
public static class NexidClaimsSecurity
{
    public const string Subject = "sub";
    public const string TenantId = "tid";
    public const string TenantSlug = "tenant";
    public const string HomeTenantId = "home_tid";
    public const string SessionId = "sid";
    public const string AuthMethod = "amr";
    public const string AuthTime = "auth_time";
    public const string AdminRole = "admin_role";
    public const string Name = "name";
    public const string Use = "use";
    public const string Service = "svc";
    public const string Actor = "act";
    public const string Stage = "stage";
    public const string PendingId = "pid";
    public const string JwtId = "jti";
}
