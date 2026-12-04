using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Auditing;
using Nexid.Common.Cqrs;
using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Auth.Tenancy;
using Nexid.Tenant.Application.Abstractions;
using Nexid.Tenant.Application.Services;
using TenantEntity = Nexid.Tenant.Domain.Tenant;

namespace Nexid.Tenant.Application.Features.Common;

/// <summary>Applies a settings change to the current tenant, publishes TenantChanged (cache invalidation everywhere) and audits it.</summary>
public sealed class MutationContextCommon(ITenantContextTenancy tc, ITenantDbContextAbstractions db, LocalTenantDirectoryServices directory, IEventPublisherMessaging events, IAuditPublisherAuditing audit)
{
    public async Task<OutcomeCqrs> ApplyAsync(string eventType, Action<TenantEntity> change, CancellationToken ct)
    {
        var tenant = await db.Tenants.FirstAsync(t => t.Id == tc.Require().Id, ct);
        change(tenant);
        db.Entry(tenant).State = EntityState.Modified; // owned JSON replaced wholesale
        events.Enqueue(new TenantChangedEvents(tenant.Id) { TenantId = tenant.Id });
        audit.Enqueue(new AuditEntryAuditing(eventType) { TargetType = "tenant", TargetId = tenant.Id.ToString() });
        await db.SaveChangesAsync(ct);
        directory.Invalidate(tenant.Id, tenant.Slug);
        return OutcomeCqrs.NoContent();
    }
}
