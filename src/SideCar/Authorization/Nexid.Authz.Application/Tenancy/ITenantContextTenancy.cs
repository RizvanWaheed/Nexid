using Nexid.Common.Tenancy;

namespace Nexid.Authz.Tenancy;

/// <summary>
/// Request-scoped tenant (a Nexid organisation, from the <c>tenant_id</c> claim of the caller's token); drives the EF
/// query filters and the cross-tenant write guard. Background work enters the system scope explicitly
/// (<see cref="ITenantScopeTenancy.EnterSystemScope"/>).
/// </summary>
public interface ITenantContextTenancy : ITenantScopeTenancy
{
    void Set(Guid tenantId);
}

public sealed class TenantContextTenancy : ITenantContextTenancy
{
    public Guid? TenantId { get; private set; }
    public bool IsSystem { get; private set; }

    public void Set(Guid tenantId)
    {
        if (tenantId == Guid.Empty) throw new ArgumentException("Empty tenant id.", nameof(tenantId));
        if (TenantId is Guid current && current != tenantId)
            throw new InvalidOperationException("The tenant of a request cannot change.");
        TenantId = tenantId;
        AmbientTenantTenancy.Current = tenantId;
    }

    public void EnterSystemScope() => IsSystem = true;
}

public static class TenantContextExtensionsTenancy
{
    public static Guid Require(this ITenantContextTenancy context) =>
        context.TenantId ?? throw new InvalidOperationException("This operation needs a tenant (tenant_id claim or X-Authz-Tenant).");
}

/// <summary>
/// The tenant of the current async flow, for code that has no request scope (HTTP message handlers created by
/// IHttpClientFactory). Set together with <see cref="ITenantContextTenancy"/>.
/// </summary>
public static class AmbientTenantTenancy
{
    private static readonly AsyncLocal<Guid?> Value = new();

    public static Guid? Current
    {
        get => Value.Value;
        set => Value.Value = value;
    }
}
