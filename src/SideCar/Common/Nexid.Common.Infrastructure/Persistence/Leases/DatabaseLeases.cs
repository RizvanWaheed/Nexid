using Microsoft.EntityFrameworkCore;

namespace Nexid.Common.Persistence.Leases;

/// <summary>
/// Portable distributed locking on top of the platform's lease table (bus.leases, authz_meta.leases) (same SQL on PostgreSQL, SQL Server, Oracle and MySQL):
/// a lease is acquired with a conditional UPDATE (free, expired or already ours) or, the first time, an INSERT whose
/// primary key arbitrates races. Use a DbContext from a dedicated scope: the INSERT path calls SaveChanges.
/// </summary>
public static class DatabaseLeases
{
    /// <summary>Identifies this process as a lease owner.</summary>
    public static readonly string ProcessOwner = $"{Environment.MachineName}:{Environment.ProcessId}:{Guid.NewGuid():N}";

    /// <summary>Acquires or renews the lease until now + <paramref name="ttl"/>; false when another owner holds it.</summary>
    public static async Task<bool> TryAcquireLeaseAsync(this TenantScopedDbContextPersistence db, string name, TimeSpan ttl, TimeProvider time, CancellationToken ct,
        string? owner = null)
    {
        owner ??= ProcessOwner;
        var now = time.GetUtcNow();
        var until = now + ttl;
        var updated = await db.Leases
            .Where(l => l.Name == name && (l.Owner == owner || l.ExpiresAt < now))
            .ExecuteUpdateAsync(s => s.SetProperty(l => l.Owner, owner).SetProperty(l => l.ExpiresAt, until), ct);
        if (updated > 0) return true;
        if (await db.Leases.AsNoTracking().AnyAsync(l => l.Name == name, ct)) return false;

        var lease = new DistributedLease { Name = name, Owner = owner, ExpiresAt = until };
        db.Leases.Add(lease);
        try
        {
            await db.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateException)
        {
            return false; // another process inserted the row first
        }
        finally
        {
            db.Entry(lease).State = EntityState.Detached;
        }
    }

    /// <summary>Waits (polling) until the lease is acquired or <paramref name="timeout"/> elapses.</summary>
    public static async Task<bool> AcquireLeaseAsync(this TenantScopedDbContextPersistence db, string name, TimeSpan ttl, TimeSpan timeout, TimeProvider time,
        CancellationToken ct, string? owner = null)
    {
        var deadline = time.GetUtcNow() + timeout;
        while (true)
        {
            if (await db.TryAcquireLeaseAsync(name, ttl, time, ct, owner)) return true;
            if (time.GetUtcNow() >= deadline) return false;
            await Task.Delay(TimeSpan.FromSeconds(1), time, ct);
        }
    }

    public static Task<int> ReleaseLeaseAsync(this TenantScopedDbContextPersistence db, string name, CancellationToken ct, string? owner = null)
    {
        owner ??= ProcessOwner;
        return db.Leases.Where(l => l.Name == name && l.Owner == owner).ExecuteDeleteAsync(ct);
    }
}
