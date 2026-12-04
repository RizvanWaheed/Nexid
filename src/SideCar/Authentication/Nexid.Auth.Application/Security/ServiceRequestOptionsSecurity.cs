namespace Nexid.Auth.Security;

public static class ServiceRequestOptionsSecurity
{
    /// <summary>Explicit tenant for a call made outside the ambient tenant (e.g. while provisioning a new tenant).</summary>
    public static readonly HttpRequestOptionsKey<Guid?> TenantOverride = new("nexid.tenant");
}
