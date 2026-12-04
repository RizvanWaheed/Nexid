using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Nexid.Audit.Application.Options;
using Nexid.Audit.Infrastructure.Persistence;
using Nexid.Common.Persistence.Leases;
using Nexid.Auth.Tenancy;
using Nexid.Auth.SharedKernel;

namespace Nexid.Audit.Infrastructure.Workers;

/// <summary>
/// Prunes webhook delivery logs and owns retention of the shared event log (bus.events, bus.dead_letters).
/// Guarded by a database lease (bus.leases) so only one Audit replica prunes, on every supported engine.
/// </summary>
public sealed class AuditMaintenanceWorker(IServiceScopeFactory scopes, IOptions<RetentionOptions> options, TimeProvider time, ILogger<AuditMaintenanceWorker> logger)
    : BackgroundService
{
    private const string LeaseName = "audit.maintenance";

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(1), time);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                scope.ServiceProvider.GetRequiredService<ITenantContextTenancy>().EnterSystemScope();
                var db = scope.ServiceProvider.GetRequiredService<AuditDbContextPersistence>();
                var retention = options.Value;
                var now = time.GetUtcNow();

                if (!await db.TryAcquireLeaseAsync(LeaseName, TimeSpan.FromMinutes(30), time, stoppingToken)) continue;

                var deliveryCutoff = now.AddDays(-retention.WebhookDeliveryDays);
                var deliveries = await db.WebhookDeliveries.IgnoreQueryFilters()
                    .Where(d => d.Status != DeliveryStatusDomain.Pending && d.NextAttemptAt < deliveryCutoff).ExecuteDeleteAsync(stoppingToken);

                var busCutoff = now.AddDays(-retention.BusEventDays);
                var events = await db.OutboxEvents.Where(e => e.OccurredAt < busCutoff && e.Sequence != null).ExecuteDeleteAsync(stoppingToken);
                var deadCutoff = now.AddDays(-retention.DeadLetterDays);
                var dead = await db.DeadLetters.Where(d => d.FailedAt < deadCutoff).ExecuteDeleteAsync(stoppingToken);

                if (deliveries + events + dead > 0)
                    logger.LogInformation("Retention pruned {Deliveries} webhook deliveries, {Events} bus events, {Dead} dead letters", deliveries, events, dead);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(ex, "Audit maintenance failed");
            }
        }
    }
}
