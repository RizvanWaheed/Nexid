using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Tenant.Application.Abstractions;
using Nexid.Tenant.Application.Services;

namespace Nexid.Tenant.Application.EventHandlers;

/// <summary>Keeps every Tenant replica's in-process cache coherent.</summary>
public sealed class LocalTenantCacheInvalidationHandlerEventHandlers(ITenantDbContextAbstractions db, LocalTenantDirectoryServices directory) : EventHandlerMessaging<TenantChangedEvents>
{
    protected override async Task HandleAsync(TenantChangedEvents e, CancellationToken ct)
    {
        var slug = await db.Tenants.AsNoTracking().Where(t => t.Id == e.ChangedTenantId).Select(t => t.Slug).FirstOrDefaultAsync(ct);
        directory.Invalidate(e.ChangedTenantId, slug);
    }
}
