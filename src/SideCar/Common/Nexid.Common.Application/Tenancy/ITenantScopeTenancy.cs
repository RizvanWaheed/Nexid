namespace Nexid.Common.Tenancy;

/// <summary>
/// The part of the request-scoped tenant that the common persistence needs: the tenant whose rows are visible and
/// writable, and the system scope of background work. Each platform's <c>ITenantContextTenancy</c> extends it and is
/// registered as this interface too.
/// </summary>
public interface ITenantScopeTenancy
{
    Guid? TenantId { get; }
    bool IsSystem { get; }
    void EnterSystemScope();
}
