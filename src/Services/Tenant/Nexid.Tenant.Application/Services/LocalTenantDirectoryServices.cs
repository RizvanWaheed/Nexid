using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Nexid.Auth.Tenancy;
using Nexid.Tenant.Application.Abstractions;

namespace Nexid.Tenant.Application.Services;

/// <summary>ITenantDirectory backed by the Tenant service's own database (short in-process cache).</summary>
public sealed class LocalTenantDirectoryServices(ITenantDbContextAbstractions db, IMemoryCache cache) : ITenantDirectoryTenancy
{
    private static readonly TimeSpan Ttl = TimeSpan.FromSeconds(30);

    public Task<TenantInfoTenancy?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        cache.GetOrCreateAsync(IdKey(id), async e =>
        {
            e.AbsoluteExpirationRelativeToNow = Ttl;
            return (await db.Tenants.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id, ct))?.ToInfo();
        });

    public Task<TenantInfoTenancy?> GetBySlugAsync(string slug, CancellationToken ct = default)
    {
        var normalized = slug.Trim().ToLowerInvariant();
        return cache.GetOrCreateAsync(SlugKey(normalized), async e =>
        {
            e.AbsoluteExpirationRelativeToNow = Ttl;
            return (await db.Tenants.AsNoTracking().FirstOrDefaultAsync(t => t.Slug == normalized, ct))?.ToInfo();
        });
    }

    public async Task<bool> IsSelfOrDescendantAsync(Guid ancestorId, Guid descendantId, CancellationToken ct = default)
    {
        var current = descendantId;
        for (var depth = 0; depth < 32; depth++)
        {
            if (current == ancestorId) return true;
            var parent = await db.Tenants.AsNoTracking().Where(t => t.Id == current).Select(t => t.ParentTenantId).FirstOrDefaultAsync(ct);
            if (parent is not Guid p) return false;
            current = p;
        }
        return false;
    }

    public void Invalidate(Guid id, string? slug)
    {
        cache.Remove(IdKey(id));
        if (slug is not null) cache.Remove(SlugKey(slug));
    }

    private static string IdKey(Guid id) => $"local-tenant:id:{id:N}";
    private static string SlugKey(string slug) => $"local-tenant:slug:{slug}";
}
