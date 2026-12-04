using Nexid.Common.Tenancy;

namespace Nexid.Auth.Tenancy;

/// <summary>
/// Request-scoped ambient tenant; drives EF query filters and the cross-tenant write guard. <see cref="ITenantScopeTenancy"/>
/// gives the tenant id, the system scope and <see cref="ITenantScopeTenancy.EnterSystemScope"/>.
/// </summary>
public interface ITenantContextTenancy : ITenantScopeTenancy
{
    TenantInfoTenancy? Tenant { get; }
    void Set(TenantInfoTenancy tenant);
}
