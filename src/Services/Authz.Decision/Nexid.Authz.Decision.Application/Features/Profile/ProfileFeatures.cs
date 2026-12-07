using Microsoft.EntityFrameworkCore;
using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Persistence;
using Nexid.Authz.Security;
using Nexid.Authz.Decision.Application.Abstractions;
using Nexid.Authz.Decision.Application.Contracts;
using Nexid.Authz.Decision.Domain;
using Nexid.Authz.SharedKernel;
using Nexid.Common.Deployment;
using Nexid.Common.SharedKernel;

namespace Nexid.Authz.Decision.Application.Features.Profile;

/// <summary>GET <c>/v1/decision/profile</c>: The tenant's access-control profile (enabled models, entitlement delivery).</summary>
public sealed record GetAccessProfileQueryProfile : IQueryCqrs<AccessProfileViewContracts>;

/// <summary>PUT <c>/v1/decision/profile</c>: Replace the profile (optimistic: pass <c>version</c>).</summary>
public sealed record UpdateAccessProfileCommandProfile(AccessProfileInputContracts Input) : ICommandCqrs<OutcomeCqrs>;

/// <summary>GET <c>/internal/v1/profile</c>: Enabled models, for the model gate of the engines.</summary>
public sealed record GetProfileSummaryQueryProfile : IQueryCqrs<ProfileSummaryContracts>;

internal static class ProfileSupportProfile
{
    public static async Task<IReadOnlyList<string>> WarningsAsync(IDecisionDbContextAbstractions db, AccessProfile profile, DeployedModulesDeployment modules,
        CancellationToken ct)
    {
        var warnings = new List<string>();
        var absent = profile.EnabledModels.Where(m => !modules.IsDeployed(ServiceNames.Host(m))).ToList();
        if (absent.Count > 0)
            warnings.Add($"Enabled model(s) {string.Join(", ", absent)} are not deployed in this installation (Nexid:Modules); they are skipped.");
        if (!modules.IsDeployed(ServiceNames.Host(ServiceNames.Groups)) && (profile.Enabled(ServiceNames.Rbac) || profile.Enabled(ServiceNames.Abac)))
            warnings.Add("The Groups service is not deployed: subjects have no groups, so RBAC and ABAC use direct assignments and attributes only.");
        var settings = await db.Settings.AsNoTracking().FirstOrDefaultAsync(ct) ?? DecisionSettings.Defaults();
        var offDefaults = settings.DefaultEngines.Where(e => !profile.Enabled(e)).ToList();
        if (offDefaults.Count > 0) warnings.Add($"The default engines include disabled model(s) {string.Join(", ", offDefaults)}; they are skipped.");
        if (settings.DefaultEngines.All(e => !profile.Enabled(e)))
            warnings.Add("No default engine is enabled: requests without a binding are denied.");
        foreach (var b in await db.Bindings.AsNoTracking().OrderBy(b => b.Name).ToListAsync(ct))
        {
            var off = b.Engines.Where(e => !profile.Enabled(e)).ToList();
            if (off.Count == b.Engines.Count) warnings.Add($"Binding {b.Name} uses only disabled models: its requests are denied.");
            else if (off.Count > 0) warnings.Add($"Binding {b.Name} uses disabled model(s) {string.Join(", ", off)}; they are skipped.");
        }
        if (profile.Delivery == EntitlementDelivery.Token && profile.Enabled("rebac"))
            warnings.Add("Relationships (ReBAC) are never put in tokens: resource checks still go to the decision point.");
        return warnings;
    }
}

public sealed class GetAccessProfileQueryHandlerProfile(IDecisionDbContextAbstractions db, DeployedModulesDeployment modules)
    : IQueryHandlerCqrs<GetAccessProfileQueryProfile, AccessProfileViewContracts>
{
    public async Task<AccessProfileViewContracts> HandleAsync(GetAccessProfileQueryProfile query, CancellationToken ct)
    {
        var profile = await db.Profiles.AsNoTracking().FirstOrDefaultAsync(ct) ?? AccessProfile.Defaults();
        return AccessProfileViewContracts.From(profile, await ProfileSupportProfile.WarningsAsync(db, profile, modules, ct));
    }
}

public sealed class UpdateAccessProfileCommandHandlerProfile(IDecisionDbContextAbstractions db, IRevisionWriterPersistence writer, ICallerSecurity caller, TimeProvider time,
    DeployedModulesDeployment modules)
    : ICommandHandlerCqrs<UpdateAccessProfileCommandProfile, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(UpdateAccessProfileCommandProfile command, CancellationToken ct)
    {
        var i = command.Input;
        var candidate = new AccessProfile
        {
            EnabledModels = (i.EnabledModels ?? []).Select(m => m.Trim().ToLowerInvariant()).ToList(),
            Delivery = i.Delivery,
            Content = (i.Content ?? AccessProfile.Defaults().Content).Select(c => c.Trim().ToLowerInvariant()).Distinct().ToList(),
            Attributes = (i.Attributes ?? []).Select(a => a.Trim()).Distinct(StringComparer.Ordinal).ToList(),
            IncludeInIdToken = i.IncludeInIdToken,
            AllTokens = i.AllTokens,
            MaxTokenBytes = i.MaxTokenBytes,
            CacheSeconds = i.CacheSeconds,
        };
        // Content of a disabled model is dropped rather than refused when the caller kept the default content.
        if (i.Content is null) candidate.Content = candidate.Content.Where(c => AccessProfile.ContentSources[c].Any(candidate.Enabled)).ToList();
        var problems = AccessProfileRules.Problems(candidate).ToList();
        // A model can only be enabled where it runs (Nexid:Modules); the console offers only deployed models.
        problems.AddRange(candidate.EnabledModels.Where(m => ServiceNames.Engines.Contains(m) && !modules.IsDeployed(ServiceNames.Host(m)))
            .Select(m => $"The {m} model is not deployed in this installation."));
        if (problems.Count > 0)
            throw new DomainValidationExceptionDomain(problems[0], new Dictionary<string, string[]> { ["profile"] = [.. problems] });

        var (_, view) = await writer.WriteAsync("profile.updated", async _ =>
        {
            var profile = await db.Profiles.FirstOrDefaultAsync(ct);
            if (profile is null)
            {
                profile = AccessProfile.Defaults();
                profile.Version = 0;
                db.Profiles.Add(profile);
            }
            if (i.Version is int v && v != profile.Version)
                throw new ConflictExceptionDomain($"The profile changed (version {profile.Version}); reload it.", "version_conflict");
            profile.EnabledModels = candidate.EnabledModels;
            profile.Delivery = candidate.Delivery;
            profile.Content = candidate.Content;
            profile.Attributes = candidate.Attributes;
            profile.IncludeInIdToken = candidate.IncludeInIdToken;
            profile.AllTokens = candidate.AllTokens;
            profile.MaxTokenBytes = candidate.MaxTokenBytes;
            profile.CacheSeconds = candidate.CacheSeconds;
            profile.Version++;
            profile.UpdatedAt = time.GetUtcNow();
            profile.UpdatedBy = caller.Id;
            return (AccessProfileViewContracts.From(profile, await ProfileSupportProfile.WarningsAsync(db, profile, modules, ct)),
                $"Models {string.Join("+", profile.EnabledModels)}; delivery {profile.Delivery} ({string.Join(",", profile.Content)})");
        }, ct);
        return OutcomeCqrs.Ok(view);
    }
}

public sealed class GetProfileSummaryQueryHandlerProfile(Services.DecisionSnapshotsServices snapshots) : IQueryHandlerCqrs<GetProfileSummaryQueryProfile, ProfileSummaryContracts>
{
    public async Task<ProfileSummaryContracts> HandleAsync(GetProfileSummaryQueryProfile query, CancellationToken ct)
    {
        var (config, revision) = await snapshots.ConfigAsync(null, ct);
        return new ProfileSummaryContracts(config.Profile.EnabledModels, revision);
    }
}
