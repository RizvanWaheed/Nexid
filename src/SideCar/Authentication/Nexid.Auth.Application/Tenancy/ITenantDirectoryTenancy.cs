namespace Nexid.Auth.Tenancy;

/// <summary>Tenant lookups. The Tenant service implements it against its database; everyone else over HTTP with caching.</summary>
public interface ITenantDirectoryTenancy
{
    Task<TenantInfoTenancy?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<TenantInfoTenancy?> GetBySlugAsync(string slug, CancellationToken ct = default);
    Task<bool> IsSelfOrDescendantAsync(Guid ancestorId, Guid descendantId, CancellationToken ct = default);
}
