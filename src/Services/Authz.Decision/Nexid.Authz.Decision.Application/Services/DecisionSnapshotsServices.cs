using Microsoft.EntityFrameworkCore;
using Nexid.Authz.Contracts;
using Nexid.Authz.Persistence;
using Nexid.Authz.Decision.Application.Abstractions;
using Nexid.Authz.Decision.Domain;

namespace Nexid.Authz.Decision.Application.Services;

public sealed record DecisionConfigServices(IReadOnlyList<EngineBinding> Bindings, DecisionSettings Settings, AccessProfile Profile);

/// <summary>Bindings and settings of a tenant, cached per configuration revision.</summary>
public sealed class DecisionSnapshotsServices(IDecisionDbContextAbstractions db, SnapshotCachePersistence cache)
{
    public Task<(DecisionConfigServices Config, long Revision)> ConfigAsync(ConsistencyContracts? consistency, CancellationToken ct) =>
        cache.GetAsync("decision.config", consistency, async (_, c) =>
        {
            var bindings = await db.Bindings.AsNoTracking().ToListAsync(c);
            var settings = await db.Settings.AsNoTracking().FirstOrDefaultAsync(c) ?? DecisionSettings.Defaults();
            var profile = await db.Profiles.AsNoTracking().FirstOrDefaultAsync(c) ?? AccessProfile.Defaults();
            return new DecisionConfigServices(bindings, settings, profile);
        }, ct);
}
