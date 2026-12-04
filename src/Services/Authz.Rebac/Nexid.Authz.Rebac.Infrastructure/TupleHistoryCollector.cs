using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Nexid.Common.Persistence.Leases;
using Nexid.Authz.Tenancy;
using Nexid.Authz.Rebac.Infrastructure.Persistence;

namespace Nexid.Authz.Rebac.Infrastructure;

/// <summary><c>Authz:Rebac</c>.</summary>
public sealed class RebacOptions
{
    public const string Section = "Authz:Rebac";

    /// <summary>How long deleted relationships are kept for snapshot reads and the change feed (default 7 days).</summary>
    public int HistoryRetentionDays { get; set; } = 7;
}

/// <summary>
/// Removes relationship versions deleted longer ago than the retention, for every tenant, once an hour on one replica
/// (database lease). Reads at revisions older than the retention may then miss deleted tuples.
/// </summary>
public sealed class TupleHistoryCollector(IServiceScopeFactory scopes, IOptions<RebacOptions> options, TimeProvider time, ILogger<TupleHistoryCollector> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(TimeSpan.FromMinutes(1), time, stoppingToken);
        using var timer = new PeriodicTimer(TimeSpan.FromHours(1), time);
        do
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                scope.ServiceProvider.GetRequiredService<ITenantContextTenancy>().EnterSystemScope();
                var db = scope.ServiceProvider.GetRequiredService<RebacDbContextPersistence>();
                if (!await db.TryAcquireLeaseAsync("authz.rebac.gc", TimeSpan.FromMinutes(30), time, stoppingToken)) continue;
                var cutoff = time.GetUtcNow().AddDays(-Math.Max(1, options.Value.HistoryRetentionDays));
                var removed = await db.Tuples.IgnoreQueryFilters().Where(t => !t.Live && t.DeletedAt < cutoff).ExecuteDeleteAsync(stoppingToken);
                if (removed > 0) logger.LogInformation("Removed {Count} relationship versions deleted before {Cutoff:O}", removed, cutoff);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(ex, "Relationship history collection failed; retrying in an hour");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
