namespace Nexid.Auth.Tenancy;

public sealed class TenantContextTenancy : ITenantContextTenancy
{
    public Guid? TenantId => Tenant?.Id;
    public TenantInfoTenancy? Tenant { get; private set; }
    public bool IsSystem { get; private set; }

    public void Set(TenantInfoTenancy tenant)
    {
        Tenant = tenant ?? throw new ArgumentNullException(nameof(tenant));
        AmbientTenantTenancy.Current = tenant.Id;
    }

    public void EnterSystemScope() => IsSystem = true;
}
