using Nexid.Auth.SharedKernel;
using Microsoft.Extensions.Caching.Memory;
using Nexid.Auth.Contracts;
using Nexid.Auth.Tenancy;
using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Clients;

/// <summary>Port implemented by <c>TenantClient</c>.</summary>
[WireName("ITenantClient")]
public interface ITenantClientClientContracts
{
    Task<TenantInfoTenancy?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<TenantInfoTenancy?> GetBySlugAsync(string slug, CancellationToken ct = default);
    Task<bool> IsSelfOrDescendantAsync(Guid ancestorId, Guid descendantId, CancellationToken ct = default);
    Task<IReadOnlyList<TenantChildDtoContracts>> GetChildrenAsync(Guid id, CancellationToken ct = default);
    void Invalidate(Guid id);
}
