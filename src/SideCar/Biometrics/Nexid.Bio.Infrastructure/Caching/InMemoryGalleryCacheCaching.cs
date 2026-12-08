using System.Collections.Concurrent;
using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Nexid.Bio.Abstractions;
using Nexid.Bio.Contracts;
using Nexid.Bio.Domain;
using Nexid.Common.Tenancy;

namespace Nexid.Bio.Caching;

/// <summary>
/// Per-tenant in-memory gallery of decrypted, prepared templates for 1:N search. Loads are single-flight per tenant,
/// failures are not cached, and the TTL bounds staleness across replicas. Suitable up to the low hundreds of thousands of
/// templates per tenant and modality; beyond that put a dedicated matcher or ANN index behind <see cref="IGalleryCacheAbstractions"/>.
/// </summary>
internal sealed class InMemoryGalleryCacheCaching(
    IServiceScopeFactory scopeFactory,
    IBiometricEngineAbstractions engine,
    ITemplateProtectorAbstractions protector,
    IOptions<GalleryCacheOptionsCaching> options,
    TimeProvider time,
    ILogger<InMemoryGalleryCacheCaching> logger) : IGalleryCacheAbstractions
{
    private readonly ConcurrentDictionary<Guid, Lazy<Task<Snapshot>>> _tenants = new();

    public async ValueTask<IReadOnlyList<GalleryEntryContracts>> GetAsync(Guid tenantId, CancellationToken ct)
    {
        for (var attempt = 0; ; attempt++)
        {
            var lazy = _tenants.GetOrAdd(tenantId, id => new Lazy<Task<Snapshot>>(() => LoadAsync(id), LazyThreadSafetyMode.ExecutionAndPublication));
            Snapshot snapshot;
            try
            {
                snapshot = await lazy.Value.WaitAsync(ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch
            {
                _tenants.TryRemove(new KeyValuePair<Guid, Lazy<Task<Snapshot>>>(tenantId, lazy));
                throw;
            }
            if (attempt == 0 && time.GetElapsedTime(snapshot.LoadedAt) > options.Value.TimeToLive)
            {
                _tenants.TryRemove(new KeyValuePair<Guid, Lazy<Task<Snapshot>>>(tenantId, lazy));
                continue;
            }
            return snapshot.Entries;
        }
    }

    public void Invalidate(Guid tenantId) => _tenants.TryRemove(tenantId, out _);

    private async Task<Snapshot> LoadAsync(Guid tenantId)
    {
        if (!engine.IsAvailable) return new Snapshot([], time.GetTimestamp());
        await using var scope = scopeFactory.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<ITenantScopeTenancy>().EnterSystemScope();
        var db = scope.ServiceProvider.GetRequiredService<IBiometricDbContextAbstractions>();
        var rows = from t in db.Templates.IgnoreQueryFilters().AsNoTracking()
                   join s in db.SubjectReplicas.IgnoreQueryFilters().AsNoTracking() on new { t.TenantId, t.SubjectId } equals new { s.TenantId, s.SubjectId }
                   where t.TenantId == tenantId && t.Algorithm == engine.Algorithm && !s.IsDeleted && s.Status == BiometricSubjectStatusDomain.Active
                   select new GalleryRecordContracts(t.Id, t.SubjectId, s.ExternalId, s.UserId, t.Position, t.ProtectedData);

        var entries = new List<GalleryEntryContracts>();
        var failed = 0;
        await foreach (var record in rows.AsAsyncEnumerable())
        {
            byte[]? raw = null;
            try
            {
                raw = protector.Unprotect(record.ProtectedData, new TemplateBindingContracts(tenantId, record.SubjectId, engine.Modality, record.Position, engine.Algorithm));
                entries.Add(new GalleryEntryContracts(record.SubjectId, record.ExternalId, record.UserId, record.TemplateId, record.Position, engine.Prepare(raw)));
            }
            catch (Exception ex) when (ex is CryptographicException or InvalidDataException or ArgumentException)
            {
                failed++;
                logger.LogError(ex, "Skipping template {TemplateId}: it cannot be decrypted or parsed", record.TemplateId);
            }
            finally
            {
                if (raw is not null) CryptographicOperations.ZeroMemory(raw);
            }
        }
        logger.LogInformation("Loaded {Count} gallery templates for tenant {TenantId} ({Failed} skipped)", entries.Count, tenantId, failed);
        return new Snapshot(entries, time.GetTimestamp());
    }

    private sealed record Snapshot(IReadOnlyList<GalleryEntryContracts> Entries, long LoadedAt);
}
