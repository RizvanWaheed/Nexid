using System.Threading.Channels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Nexid.Authz.Diagnostics;
using Nexid.Common.Persistence.Leases;
using Nexid.Authz.Tenancy;
using Nexid.Authz.Decision.Application.Abstractions;
using Nexid.Authz.Decision.Domain;
using Nexid.Authz.Decision.Infrastructure.Persistence;

namespace Nexid.Authz.Decision.Infrastructure.Logging;

/// <summary>
/// In-memory bounded queue (10 000 records). When the database cannot keep up, new records are dropped and counted
/// (<c>authz.decision_log.dropped</c>): decisions are never slowed down or failed by the audit trail.
/// </summary>
public sealed class DecisionLogQueueLogging : IDecisionLogAbstractions
{
    public const int Capacity = 10_000;

    private static readonly System.Diagnostics.Metrics.Counter<long> Dropped =
        AuthzActivityDiagnostics.Meter.CreateCounter<long>("authz.decision_log.dropped", description: "Decision log records dropped because the queue was full");

    private readonly Channel<DecisionRecord> channel = Channel.CreateBounded<DecisionRecord>(new BoundedChannelOptions(Capacity)
    {
        FullMode = BoundedChannelFullMode.DropWrite,
        SingleReader = true,
    }, _ => Dropped.Add(1));

    public ChannelReader<DecisionRecord> Reader => channel.Reader;

    public void Enqueue(DecisionRecord record) => channel.Writer.TryWrite(record);

    public void Complete() => channel.Writer.TryComplete();
}

/// <summary>Writes queued decision records in batches (up to 500 per second) and enforces each tenant's log retention hourly.</summary>
public sealed class DecisionLogWriterLogging(DecisionLogQueueLogging queue, IServiceScopeFactory scopes, TimeProvider time, ILogger<DecisionLogWriterLogging> logger)
    : BackgroundService
{
    private const int BatchSize = 500;
    private DateTimeOffset nextRetention = DateTimeOffset.MinValue;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var batch = new List<DecisionRecord>(BatchSize);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var window = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
                window.CancelAfter(TimeSpan.FromSeconds(1));
                try
                {
                    while (batch.Count < BatchSize && await queue.Reader.WaitToReadAsync(window.Token))
                        while (batch.Count < BatchSize && queue.Reader.TryRead(out var record)) batch.Add(record);
                }
                catch (OperationCanceledException) when (!stoppingToken.IsCancellationRequested)
                {
                    // One-second window elapsed.
                }

                if (batch.Count > 0)
                {
                    await WriteAsync(batch, stoppingToken);
                    batch.Clear();
                }
                if (time.GetUtcNow() >= nextRetention)
                {
                    nextRetention = time.GetUtcNow().AddHours(1);
                    await EnforceRetentionAsync(stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Writing {Count} decision records failed; they are dropped", batch.Count);
                batch.Clear();
                await Task.Delay(TimeSpan.FromSeconds(5), time, stoppingToken).ContinueWith(_ => { }, TaskScheduler.Default);
            }
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        await base.StopAsync(cancellationToken);
        // Flush what is left on shutdown.
        var rest = new List<DecisionRecord>();
        while (queue.Reader.TryRead(out var record)) rest.Add(record);
        if (rest.Count > 0)
        {
            try { await WriteAsync(rest, cancellationToken); }
            catch (Exception ex) { logger.LogWarning(ex, "Dropped {Count} decision records at shutdown", rest.Count); }
        }
    }

    private async Task WriteAsync(List<DecisionRecord> records, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<ITenantContextTenancy>().EnterSystemScope();
        var db = scope.ServiceProvider.GetRequiredService<DecisionDbContextPersistence>();
        db.ChangeTracker.AutoDetectChangesEnabled = false;
        db.Records.AddRange(records);
        await db.SaveChangesAsync(ct);
    }

    private async Task EnforceRetentionAsync(CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<ITenantContextTenancy>().EnterSystemScope();
        var db = scope.ServiceProvider.GetRequiredService<DecisionDbContextPersistence>();
        if (!await db.TryAcquireLeaseAsync("authz.decision.retention", TimeSpan.FromMinutes(30), time, ct)) return;
        var now = time.GetUtcNow();
        var tenants = await db.Settings.IgnoreQueryFilters().AsNoTracking().Select(s => new { s.TenantId, s.LogRetentionDays }).ToListAsync(ct);
        var removed = 0;
        foreach (var t in tenants)
        {
            var cutoff = now.AddDays(-t.LogRetentionDays);
            removed += await db.Records.IgnoreQueryFilters().Where(r => r.TenantId == t.TenantId && r.At < cutoff).ExecuteDeleteAsync(ct);
        }
        // Tenants without settings use the default retention.
        var known = tenants.Select(t => t.TenantId).ToList();
        var defaultCutoff = now.AddDays(-DecisionSettings.Defaults().LogRetentionDays);
        removed += await db.Records.IgnoreQueryFilters().Where(r => !known.Contains(r.TenantId) && r.At < defaultCutoff).ExecuteDeleteAsync(ct);
        if (removed > 0) logger.LogInformation("Removed {Count} decision records past retention", removed);
    }
}
