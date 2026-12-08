using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Auth.Biometric.Application.Abstractions;
using Nexid.Auth.Biometric.Domain;

namespace Nexid.Auth.Biometric.Application.Services;

/// <summary>The factor projection: one row per user and modality, mirrored to the session service as <c>biometric:{modality}</c>.</summary>
public sealed class BiometricFactorService(IBiometricAuthDbContextAbstractions db, IEventPublisherMessaging events)
{
    public async Task EnrolledAsync(Guid tenantId, Guid userId, string modality, DateTimeOffset at, CancellationToken ct)
    {
        if (await db.Factors.IgnoreQueryFilters().AnyAsync(f => f.TenantId == tenantId && f.UserId == userId && f.Modality == modality, ct)) return;
        db.Factors.Add(new BiometricFactor { TenantId = tenantId, UserId = userId, Modality = modality, EnrolledAt = at });
        events.Enqueue(new FactorEnrolledEvents(userId, BiometricFactor.MethodOf(modality)) { TenantId = tenantId });
        await db.SaveChangesAsync(ct);
    }

    public async Task RemovedAsync(Guid tenantId, Guid userId, string? modality, CancellationToken ct)
    {
        var factors = await db.Factors.IgnoreQueryFilters()
            .Where(f => f.TenantId == tenantId && f.UserId == userId && (modality == null || f.Modality == modality)).ToListAsync(ct);
        if (factors.Count == 0) return;
        db.Factors.RemoveRange(factors);
        foreach (var factor in factors) events.Enqueue(new FactorRemovedEvents(userId, factor.Method) { TenantId = tenantId });
        await db.SaveChangesAsync(ct);
    }

    /// <summary>A modality service signed the user in with this factor.</summary>
    public async Task UsedAsync(Guid tenantId, Guid userId, string modality, DateTimeOffset at, CancellationToken ct)
    {
        var factor = await db.Factors.IgnoreQueryFilters().FirstOrDefaultAsync(f => f.TenantId == tenantId && f.UserId == userId && f.Modality == modality, ct);
        if (factor is null || factor.LastUsedAt >= at) return;
        factor.LastUsedAt = at;
        await db.SaveChangesAsync(ct);
    }
}
