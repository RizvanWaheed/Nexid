using Microsoft.Extensions.Caching.Memory;
using Nexid.Auth.Contracts;
using Nexid.Auth.Http;
using Nexid.Auth.Tenancy;

namespace Nexid.Auth.Clients;

/// <summary>Cached tenant lookups against the Tenant service (60 s, dropped on TenantChanged).</summary>
public sealed class TenantClient(HttpClient http, IMemoryCache cache) : ServiceClientBaseHttp(http, ServiceNames.Tenant), ITenantDirectoryTenancy, ITenantClientClientContracts
{
    private static readonly TimeSpan Ttl = TimeSpan.FromSeconds(60);

    public Task<TenantInfoTenancy?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        cache.GetOrCreateAsync(IdKey(id), e =>
        {
            e.AbsoluteExpirationRelativeToNow = Ttl;
            return GetAsync<TenantInfoTenancy>($"internal/tenants/{id}", ct);
        });

    public Task<TenantInfoTenancy?> GetBySlugAsync(string slug, CancellationToken ct = default) =>
        cache.GetOrCreateAsync($"tenant:slug:{slug.Trim().ToLowerInvariant()}", e =>
        {
            e.AbsoluteExpirationRelativeToNow = Ttl;
            return GetAsync<TenantInfoTenancy>($"internal/tenants/by-slug/{Uri.EscapeDataString(slug.Trim().ToLowerInvariant())}", ct);
        });

    public async Task<bool> IsSelfOrDescendantAsync(Guid ancestorId, Guid descendantId, CancellationToken ct = default) =>
        ancestorId == descendantId || (await GetAsync<BoolDtoContracts>($"internal/tenants/{ancestorId}/descendants/{descendantId}", ct))?.Value == true;

    public async Task<IReadOnlyList<TenantChildDtoContracts>> GetChildrenAsync(Guid id, CancellationToken ct = default) =>
        await GetAsync<List<TenantChildDtoContracts>>($"internal/tenants/{id}/children", ct) ?? [];

    public void Invalidate(Guid id) => cache.Remove(IdKey(id));

    private static string IdKey(Guid id) => $"tenant:id:{id:N}";
}
