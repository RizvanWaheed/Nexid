using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Persistence;
using Nexid.Common.Persistence.Leases;

namespace Nexid.Auth.Messaging;

/// <summary>
/// Numbers committed events in the order they become visible. Producers insert events with a null sequence inside their
/// business transaction; only committed rows are visible to the sequencer, and one sequencer runs at a time (lease +
/// unique sequence index), so consumers reading "sequence &gt; offset" can never skip an event of a slow transaction.
/// This works identically on PostgreSQL, SQL Server, Oracle and MySQL (no engine-specific snapshot functions).
/// </summary>
public static class EventSequencerMessaging
{
    public const string LeaseName = "bus.sequencer";
    private const int BatchSize = 500;

    /// <summary>Assigns sequence numbers to pending events; returns how many were numbered (0 when another process holds the lease).</summary>
    public static async Task<int> RunAsync(ServiceDbContextPersistence db, TimeProvider time, CancellationToken ct)
    {
        if (!await db.TryAcquireLeaseAsync(LeaseName, TimeSpan.FromSeconds(30), time, ct)) return 0;
        var total = 0;
        while (true)
        {
            var numbered = await db.Database.CreateExecutionStrategy().ExecuteAsync(async token =>
            {
                await using var tx = await db.Database.BeginTransactionAsync(token);
                var pending = await db.OutboxEvents.Where(e => e.Sequence == null).OrderBy(e => e.Id).Take(BatchSize).ToListAsync(token);
                if (pending.Count == 0) return 0;
                var next = (await db.OutboxEvents.MaxAsync(e => e.Sequence, token) ?? 0) + 1;
                foreach (var e in pending) e.Sequence = next++;
                try
                {
                    await db.SaveChangesAsync(token);
                    await tx.CommitAsync(token);
                    return pending.Count;
                }
                catch (DbUpdateException)
                {
                    // A second sequencer (expired lease) committed the same numbers first: retry on the next cycle.
                    await tx.RollbackAsync(token);
                    return -1;
                }
                finally
                {
                    db.ChangeTracker.Clear();
                }
            }, ct);
            if (numbered <= 0) return total;
            total += numbered;
            if (numbered < BatchSize) return total;
        }
    }
}
