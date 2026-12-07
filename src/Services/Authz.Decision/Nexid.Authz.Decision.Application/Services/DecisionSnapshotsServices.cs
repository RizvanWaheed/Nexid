using Microsoft.EntityFrameworkCore;
using Nexid.Authz.Contracts;
using Nexid.Authz.Persistence;
using Nexid.Authz.Decision.Application.Abstractions;
using Nexid.Authz.Decision.Domain;
using Nexid.Common.Deployment;

namespace Nexid.Authz.Decision.Application.Services;

public sealed record DecisionConfigServices(IReadOnlyList<EngineBinding> Bindings, DecisionSettings Settings, AccessProfile Profile);

/// <summary>
/// Bindings and settings of a tenant, cached per configuration revision. The profile is the effective one: models the
/// tenant enabled that this installation does not deploy (Nexid:Modules) are left out, so the decision point never asks
/// them and no entitlement comes from them.
/// </summary>
public sealed class DecisionSnapshotsServices(IDecisionDbContextAbstractions db, SnapshotCachePersistence cache, DeployedModulesDeployment modules)
{
    public Task<(DecisionConfigServices Config, long Revision)> ConfigAsync(ConsistencyContracts? consistency, CancellationToken ct) =>
        cache.GetAsync("decision.config", consistency, async (_, c) =>
        {
            var bindings = await db.Bindings.AsNoTracking().ToListAsync(c);
            var settings = await db.Settings.AsNoTracking().FirstOrDefaultAsync(c) ?? DecisionSettings.Defaults();
            var profile = await db.Profiles.AsNoTracking().FirstOrDefaultAsync(c) ?? AccessProfile.Defaults();
            profile.EnabledModels = profile.EnabledModels.Where(m => modules.IsDeployed(ServiceNames.Host(m))).ToList();
            return new DecisionConfigServices(bindings, settings, profile);
        }, ct);
}
