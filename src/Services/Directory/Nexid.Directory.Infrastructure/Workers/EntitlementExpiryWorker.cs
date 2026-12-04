using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Nexid.Auth.Auditing;
using Nexid.Auth.Tenancy;
using Nexid.Directory.Infrastructure.Persistence;

namespace Nexid.Directory.Infrastructure.Workers;

/// <summary>Removes time-bound grants (approved access requests) once they expire.</summary>
public sealed class EntitlementExpiryWorker(IServiceScopeFactory scopes, TimeProvider time, ILogger<EntitlementExpiryWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(5), time);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await SweepAsync(stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(ex, "Entitlement expiry sweep failed");
            }
        }
    }

    private async Task SweepAsync(CancellationToken ct)
    {
        var now = time.GetUtcNow();
        List<Guid> tenantIds;
        await using (var scope = scopes.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<DirectoryDbContextPersistence>();
            tenantIds = await db.RoleAssignments.IgnoreQueryFilters().Where(a => a.ExpiresAt != null && a.ExpiresAt <= now).Select(a => a.TenantId)
                .Union(db.GroupMemberships.IgnoreQueryFilters().Where(m => m.ExpiresAt != null && m.ExpiresAt <= now).Select(m => m.TenantId))
                .Distinct().ToListAsync(ct);
        }

        foreach (var tenantId in tenantIds)
        {
            await using var scope = scopes.CreateAsyncScope();
            var tenant = await scope.ServiceProvider.GetRequiredService<ITenantDirectoryTenancy>().GetByIdAsync(tenantId, ct);
            if (tenant is null) continue;
            scope.ServiceProvider.GetRequiredService<ITenantContextTenancy>().Set(tenant);
            var db = scope.ServiceProvider.GetRequiredService<DirectoryDbContextPersistence>();

            var roles = await db.RoleAssignments.Where(a => a.ExpiresAt != null && a.ExpiresAt <= now).Select(a => new { a.Id, a.UserId, a.GroupId, a.AppRoleId }).ToListAsync(ct);
            var groups = await db.GroupMemberships.Where(m => m.ExpiresAt != null && m.ExpiresAt <= now).Select(m => new { m.GroupId, m.UserId }).ToListAsync(ct);
            await db.RoleAssignments.Where(a => a.ExpiresAt != null && a.ExpiresAt <= now).ExecuteDeleteAsync(ct);
            await db.GroupMemberships.Where(m => m.ExpiresAt != null && m.ExpiresAt <= now).ExecuteDeleteAsync(ct);
            if (roles.Count + groups.Count > 0)
            {
                await scope.ServiceProvider.GetRequiredService<IAuditPublisherAuditing>().RecordAsync(new AuditEntryAuditing("governance.entitlement.expired")
                {
                    ActorType = "system", Data = new { roleAssignments = roles, groupMemberships = groups },
                }, ct);
            }
        }
    }
}
