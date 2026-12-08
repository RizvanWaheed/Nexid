using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Nexid.Bio.Abstractions;
using Nexid.Bio.Contracts;
using Nexid.Bio.Persistence;
using Nexid.Bio.Security;
using Nexid.Bio.Services;
using Nexid.Common.Persistence.Leases;
using Nexid.Common.Tenancy;

namespace Nexid.Bio.Workers;

/// <summary>
/// Key rotation is a platform operation: the template key belongs to the service, not to an organisation. After the
/// active key changes, this worker re-encrypts the templates of every organisation still on an older key, in batches,
/// one replica at a time (database lease). Each template stays bound to its own organisation, subject and position.
/// </summary>
internal sealed class TemplateRewrapWorker(IServiceScopeFactory scopes, IOptions<TemplateProtectionOptionsSecurity> options, CurrentModalityService modality,
    TimeProvider time, ILogger<TemplateRewrapWorker> logger) : BackgroundService
{
    private const int BatchSize = 500;
    private static readonly TimeSpan LeaseTtl = TimeSpan.FromMinutes(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = options.Value.RewrapInterval;
        if (interval <= TimeSpan.Zero) return;
        await Task.Delay(TimeSpan.FromMinutes(1), time, stoppingToken);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RunOnceAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Template re-encryption failed; retrying in {Interval}", interval);
            }
            await Task.Delay(interval, time, stoppingToken);
        }
    }

    /// <summary>Re-encrypts every template not on the active key; returns how many were re-encrypted.</summary>
    internal async Task<int> RunOnceAsync(CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<ITenantScopeTenancy>().EnterSystemScope();
        var db = scope.ServiceProvider.GetRequiredService<BiometricDbContextPersistence>();
        var protector = scope.ServiceProvider.GetRequiredService<ITemplateProtectorAbstractions>();
        var active = protector.ActiveKeyId;
        var lease = $"bio.rewrap:{modality.Route.Slug}";
        if (!await db.Templates.IgnoreQueryFilters().AnyAsync(t => t.KeyId != active, ct)) return 0;
        if (!await db.TryAcquireLeaseAsync(lease, LeaseTtl, time, ct)) return 0;

        var failed = new List<Guid>();
        var total = 0;
        while (!ct.IsCancellationRequested && failed.Count < 10_000)
        {
            var batch = await db.Templates.IgnoreQueryFilters()
                .Where(t => t.KeyId != active && !failed.Contains(t.Id))
                .OrderBy(t => t.Id).Take(BatchSize).ToListAsync(ct);
            if (batch.Count == 0) break;
            foreach (var template in batch)
            {
                var binding = new TemplateBindingContracts(template.TenantId, template.SubjectId, template.Modality, template.Position, template.Algorithm);
                byte[]? raw = null;
                try
                {
                    raw = protector.Unprotect(template.ProtectedData, binding);
                    var wrapped = protector.Protect(raw, binding);
                    template.Rewrap(wrapped.Data, wrapped.KeyId);
                    total++;
                }
                catch (CryptographicException ex)
                {
                    failed.Add(template.Id);
                    logger.LogError(ex, "Template {TemplateId} of tenant {TenantId} cannot be decrypted with key {KeyId}", template.Id, template.TenantId, template.KeyId);
                }
                finally
                {
                    if (raw is not null) CryptographicOperations.ZeroMemory(raw);
                }
            }
            await db.SaveChangesAsync(ct);
            db.ChangeTracker.Clear();
            await db.TryAcquireLeaseAsync(lease, LeaseTtl, time, ct);
        }
        if (total > 0 || failed.Count > 0)
            logger.LogInformation("Re-encrypted {Count} {Modality} templates with key {KeyId} ({Failed} could not be decrypted)",
                total, modality.Route.Slug, active, failed.Count);
        return total;
    }
}
