using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Nexid.Auth.Ldap.Application.Services;
using Nexid.Auth.Ldap.Infrastructure.Persistence;
using Nexid.Common.Persistence.Leases;
using Nexid.Auth.Tenancy;

namespace Nexid.Auth.Ldap.Infrastructure.Workers;

/// <summary>Runs due synchronisations; a database lease (bus.leases) ensures one replica syncs at a time on every engine.</summary>
public sealed class LdapSyncWorker(IServiceScopeFactory scopes, TimeProvider time, ILogger<LdapSyncWorker> logger) : BackgroundService
{
    private const string LeaseName = "auth-ldap.sync";
    private static readonly TimeSpan LeaseTtl = TimeSpan.FromMinutes(15);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1), time);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await RunDueAsync(stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(ex, "LDAP sync scheduler failed");
            }
        }
    }

    private async Task RunDueAsync(CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<ITenantContextTenancy>().EnterSystemScope();
        var db = scope.ServiceProvider.GetRequiredService<LdapDbContextPersistence>();
        if (!await db.TryAcquireLeaseAsync(LeaseName, LeaseTtl, time, ct)) return;
        try
        {
            var now = time.GetUtcNow();
            var due = (await db.Connectors.IgnoreQueryFilters().AsNoTracking().Where(c => c.Enabled && c.SyncIntervalMinutes > 0)
                    .Select(c => new { c.Id, c.TenantId, c.LastSyncAt, c.SyncIntervalMinutes }).ToListAsync(ct))
                .Where(c => c.LastSyncAt is null || c.LastSyncAt.Value.AddMinutes(c.SyncIntervalMinutes) <= now)
                .ToList();
            foreach (var c in due)
            {
                await SyncOneAsync(c.Id, c.TenantId, ct);
                // Renew between connectors so a long run keeps the lease; stop if another replica took it over.
                if (!await db.TryAcquireLeaseAsync(LeaseName, LeaseTtl, time, ct)) return;
            }
        }
        finally
        {
            await db.ReleaseLeaseAsync(LeaseName, CancellationToken.None);
        }
    }

    private async Task SyncOneAsync(Guid connectorId, Guid tenantId, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var tenant = await scope.ServiceProvider.GetRequiredService<ITenantDirectoryTenancy>().GetByIdAsync(tenantId, ct);
        if (tenant is null || !tenant.Limits.LdapConnectors) return;
        var context = scope.ServiceProvider.GetRequiredService<ITenantContextTenancy>();
        context.Set(tenant);
        var db = scope.ServiceProvider.GetRequiredService<LdapDbContextPersistence>();
        var connector = await db.Connectors.FirstOrDefaultAsync(c => c.Id == connectorId, ct);
        if (connector is not null) await scope.ServiceProvider.GetRequiredService<LdapSyncService>().SyncAsync(connector, ct);
    }
}
