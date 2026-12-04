using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Nexid.Authz.SharedKernel;

namespace Nexid.Authz.Persistence;

public static class RevisionModelPersistence
{
    public static void Configure(ModelBuilder b)
    {
        b.Entity<TenantRevisionPersistence>(e =>
        {
            e.ToTable("revisions");
            e.HasKey(x => x.TenantId);
            e.Property(x => x.Value);
        });
        b.Entity<ChangeRecordPersistence>(e =>
        {
            e.ToTable("changes");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedOnAdd();
            e.Property(x => x.Actor).HasMaxLength(300);
            e.Property(x => x.Kind).HasMaxLength(100);
            e.Property(x => x.Summary).HasMaxLength(2000);
            e.HasIndex(x => new { x.TenantId, x.Revision });
        });
    }
}

public static class RevisionExtensionsPersistence
{
    /// <summary>Current revision of the tenant (0 before the first write).</summary>
    public static async Task<long> CurrentRevisionAsync(this ServiceDbContextPersistence db, CancellationToken ct)
    {
        var tenant = db.CurrentTenantId;
        return await db.Set<TenantRevisionPersistence>().AsNoTracking().Where(r => r.TenantId == tenant).Select(r => (long?)r.Value).FirstOrDefaultAsync(ct) ?? 0;
    }

    /// <summary>
    /// Runs <paramref name="work"/> in one transaction (inside the execution strategy, so it is retried as a whole on
    /// transient failures): increments the tenant revision first, then lets the work change the model, records the change
    /// and saves. Returns the new revision and the work's result.
    /// </summary>
    public static async Task<(long Revision, T Result)> WriteAsync<T>(this ServiceDbContextPersistence db, string actor, string kind,
        Func<long, Task<(T Result, string Summary)>> work, TimeProvider time, CancellationToken ct)
    {
        await EnsureRevisionRowAsync(db, time, ct);
        var strategy = db.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            db.ChangeTracker.Clear();
            await using IDbContextTransaction tx = await db.Database.BeginTransactionAsync(ct);
            var revision = await NextRevisionAsync(db, time, ct);
            var (result, summary) = await work(revision);
            db.Set<ChangeRecordPersistence>().Add(new ChangeRecordPersistence
            {
                Revision = revision,
                At = time.GetUtcNow(),
                Actor = Truncate(actor, 300),
                Kind = kind,
                Summary = Truncate(summary, 2000),
            });
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return (revision, result);
        });
    }

    /// <summary>Creates the tenant's revision row outside the write transaction (a concurrent creator simply wins).</summary>
    private static async Task EnsureRevisionRowAsync(ServiceDbContextPersistence db, TimeProvider time, CancellationToken ct)
    {
        var tenant = db.CurrentTenantId;
        if (tenant == Guid.Empty) throw new InvalidOperationException("A tenant is required to write.");
        if (await db.Set<TenantRevisionPersistence>().AsNoTracking().AnyAsync(r => r.TenantId == tenant, ct)) return;
        db.ChangeTracker.Clear();
        db.Set<TenantRevisionPersistence>().Add(new TenantRevisionPersistence { TenantId = tenant, Value = 0, UpdatedAt = time.GetUtcNow() });
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // Created concurrently by another request.
        }
        finally
        {
            db.ChangeTracker.Clear();
        }
    }

    private static async Task<long> NextRevisionAsync(ServiceDbContextPersistence db, TimeProvider time, CancellationToken ct)
    {
        var tenant = db.CurrentTenantId;
        var now = time.GetUtcNow();
        var revisions = db.Set<TenantRevisionPersistence>();
        var updated = await revisions.Where(r => r.TenantId == tenant)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.Value, r => r.Value + 1).SetProperty(r => r.UpdatedAt, now), ct);
        if (updated == 0) throw new InvalidOperationException("The tenant revision row is missing.");
        return await revisions.AsNoTracking().Where(r => r.TenantId == tenant).Select(r => r.Value).SingleAsync(ct);
    }

    private static string Truncate(string value, int max) => value.Length <= max ? value : value[..(max - 1)] + "…";
}

/// <summary><see cref="IRevisionWriterPersistence"/> and <see cref="IChangeLogPersistence"/> over a service's DbContext.</summary>
public sealed class RevisionWriterPersistence<TContext>(
    TContext db,
    Security.ICallerSecurity caller,
    TimeProvider time,
    Microsoft.Extensions.Caching.Distributed.IDistributedCache cache,
    Security.ServiceIdentitySecurity identity,
    Microsoft.Extensions.Logging.ILogger<RevisionWriterPersistence<TContext>> logger) : IRevisionWriterPersistence, IChangeLogPersistence
    where TContext : ServiceDbContextPersistence
{
    private static readonly Microsoft.Extensions.Caching.Distributed.DistributedCacheEntryOptions RevisionEntry =
        new() { AbsoluteExpirationRelativeToNow = TimeSpan.FromDays(30) };

    /// <summary>
    /// After the commit, publishes the new revision to <c>rev:{tenant}:{model}</c> so cached entitlements computed at an
    /// older revision are recognised as stale (by the decision point and the SDK). Best effort: a failure only delays that.
    /// </summary>
    public async Task<(long Revision, T Result)> WriteAsync<T>(string kind, Func<long, Task<(T Result, string Summary)>> work, CancellationToken ct)
    {
        var result = await db.WriteAsync(caller.Id, kind, work, time, ct);
        try
        {
            await cache.SetStringAsync(Contracts.CacheKeysContracts.Revision(db.CurrentTenantId, identity.Name),
                result.Revision.ToString(System.Globalization.CultureInfo.InvariantCulture), RevisionEntry, ct);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            Microsoft.Extensions.Logging.LoggerExtensions.LogWarning(logger, ex, "Revision {Revision} of {Model} not published to the cache", result.Revision, identity.Name);
        }
        return result;
    }

    public Task<long> CurrentAsync(CancellationToken ct) => db.CurrentRevisionAsync(ct);

    public async Task<Contracts.PageContracts<ChangeViewPersistence>> ListAsync(long? afterRevision, int limit, CancellationToken ct)
    {
        limit = Math.Clamp(limit, 1, 500);
        var query = db.Changes.AsNoTracking();
        if (afterRevision is long after) query = query.Where(c => c.Revision > after);
        var rows = await query.OrderBy(c => c.Revision).ThenBy(c => c.Id).Take(limit + 1)
            .Select(c => new ChangeViewPersistence(c.Revision, c.At, c.Actor, c.Kind, c.Summary)).ToListAsync(ct);
        var next = rows.Count > limit ? rows[limit - 1].Revision.ToString() : null;
        return new Contracts.PageContracts<ChangeViewPersistence>(rows.Take(limit).ToList(), next);
    }
}
