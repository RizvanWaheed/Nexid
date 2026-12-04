using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Nexid.Authz;
using Nexid.Authz.Contracts;
using Nexid.Authz.Diagnostics;
using Nexid.Authz.Tenancy;
using Nexid.Authz.Decision.Application.Abstractions;
using Nexid.Authz.Decision.Domain;
using Nexid.Authz.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Authz.Decision.Application.Services;

/// <summary>An enabled engine could not deliver its share: no partial entitlements are ever served or cached.</summary>
public sealed class EntitlementsUnavailableExceptionServices(string engine, Exception inner)
    : Exception($"Entitlements unavailable: the {engine} engine did not answer.", inner)
{
    public string Engine { get; } = engine;
}

/// <summary>
/// Computes, caches and serves subject entitlements according to the tenant's access profile.
/// <list type="bullet">
/// <item>Entitlements merge the enabled models: groups first (RBAC needs them for group assignments), then RBAC and
/// ABAC in parallel. If any of them fails nothing is returned — a missing deny list could grant too much.</item>
/// <item>Redis entries (<c>ent:{tenant}:{subject}</c>) live <see cref="AccessProfile.CacheSeconds"/> and are stale as
/// soon as a model publishes a newer revision (<c>rev:{tenant}:{model}</c>); stale or missing entries are recomputed.</item>
/// </list>
/// </summary>
public sealed class EntitlementService(
    DecisionSnapshotsServices snapshots,
    IEngineClientAbstractions engines,
    IDistributedCache cache,
    ITenantContextTenancy tenant,
    TimeProvider time,
    ILogger<EntitlementService> logger)
{
    public const string EntitlementsScope = "authz.entitlements";

    public async Task<(SubjectEntitlements Entitlements, AccessProfile Profile, bool Cached)> GetAsync(string subject, ConsistencyContracts? consistency, CancellationToken ct)
    {
        var (config, _) = await snapshots.ConfigAsync(consistency, ct);
        var profile = config.Profile;
        var key = CacheKeysContracts.Entitlements(tenant.Require(), subject);
        if (consistency?.Mode != ConsistencyContracts.FullyConsistent && await ReadAsync(key, ct) is { } cached
            && !cached.IsStale(await CurrentRevisionsAsync(cached.Revisions.Keys, ct)))
            return (cached, profile, true);

        var fresh = await ComputeAsync(subject, null, profile, ct);
        await WriteAsync(key, fresh, profile, ct);
        return (fresh, profile, false);
    }

    /// <summary>Claims for a token being issued now (always computed fresh).</summary>
    public async Task<TokenClaimSet?> ForTokenAsync(string subject, IReadOnlyList<string> scopes, Dictionary<string, JsonElement>? properties, CancellationToken ct)
    {
        var (config, _) = await snapshots.ConfigAsync(new ConsistencyContracts(ConsistencyContracts.FullyConsistent), ct);
        var profile = config.Profile;
        if (profile.Delivery == EntitlementDelivery.Api || (!profile.AllTokens && !scopes.Contains(EntitlementsScope))) return null;

        var entitlements = await ComputeAsync(subject, properties, profile, ct);
        var key = CacheKeysContracts.Entitlements(tenant.Require(), subject);
        var set = EntitlementClaims.Build(profile, entitlements, key);
        if (set.NeedsCache) await WriteAsync(key, entitlements, profile, ct, required: true);
        return set;
    }

    public async Task<SubjectEntitlements> ComputeAsync(string subject, Dictionary<string, JsonElement>? properties, AccessProfile profile, CancellationToken ct)
    {
        if (!SubjectKey.TryParse(subject, out var key) || key.Id == "*") throw new DomainValidationExceptionDomain("subject must be type:id.");
        using var activity = AuthzActivityDiagnostics.Source.StartActivity("authz.entitlements");
        var started = Stopwatch.GetTimestamp();
        var models = profile.EntitlementModels().ToHashSet(StringComparer.Ordinal);
        // Groups also feed RBAC's group assignments, even when the group list itself is not delivered.
        var needGroups = profile.Enabled(ServiceNames.Groups) && (models.Contains(ServiceNames.Groups) || models.Contains(ServiceNames.Rbac));

        EngineEntitlementsContracts? groups = null;
        if (needGroups) groups = await AskAsync(ServiceNames.Groups, new EntitlementsRequestContracts(key.ToString(), properties), ct);
        var groupNames = groups?.Groups ?? [];

        var others = await Task.WhenAll(models.Where(m => m != ServiceNames.Groups).Select(m => AskAsync(m,
            new EntitlementsRequestContracts(key.ToString(), properties, groupNames, m == ServiceNames.Abac ? profile.Attributes : null), ct)));
        var shares = others.Prepend(groups).OfType<EngineEntitlementsContracts>().ToList();

        var result = Merge(key.ToString(), shares, models, time.GetUtcNow());
        activity?.SetTag("authz.models", string.Join(",", shares.Select(s => s.Engine)));
        logger.LogDebug("Entitlements of {Subject} from {Models} in {Ms:F0} ms", subject, string.Join(",", models), Stopwatch.GetElapsedTime(started).TotalMilliseconds);
        return result;
    }

    /// <summary>Union of every model's share; groups are listed only when the groups model is delivered.</summary>
    public static SubjectEntitlements Merge(string subject, IReadOnlyList<EngineEntitlementsContracts> shares, IReadOnlySet<string> delivered, DateTimeOffset now)
    {
        static List<string> Union(IEnumerable<IReadOnlyList<string>?> lists) =>
            lists.SelectMany(l => l ?? []).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();

        var attributes = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        foreach (var s in shares)
            foreach (var (k, v) in s.Attributes ?? []) attributes[k] = v;
        return new SubjectEntitlements(
            subject,
            Union(shares.Select(s => s.Roles)),
            delivered.Contains(ServiceNames.Groups) ? Union(shares.Select(s => s.Groups)) : [],
            Union(shares.Select(s => s.Permissions)),
            Union(shares.Select(s => s.DeniedPermissions)),
            attributes,
            shares.ToDictionary(s => s.Engine, s => s.Revision, StringComparer.Ordinal),
            now);
    }

    private async Task<EngineEntitlementsContracts> AskAsync(string engine, EntitlementsRequestContracts request, CancellationToken ct)
    {
        try
        {
            return await engines.EntitlementsAsync(engine, request, ct) with { Engine = engine };
        }
        catch (Exception ex) when (!ct.IsCancellationRequested && ex is not DomainValidationExceptionDomain)
        {
            throw new EntitlementsUnavailableExceptionServices(engine, ex);
        }
    }

    private async Task<Dictionary<string, long>> CurrentRevisionsAsync(IEnumerable<string> models, CancellationToken ct)
    {
        var current = new Dictionary<string, long>(StringComparer.Ordinal);
        foreach (var model in models)
        {
            var value = await cache.GetStringAsync(CacheKeysContracts.Revision(tenant.Require(), model), ct);
            if (long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var revision)) current[model] = revision;
        }
        return current;
    }

    private async Task<SubjectEntitlements?> ReadAsync(string key, CancellationToken ct)
    {
        try
        {
            var bytes = await cache.GetAsync(key, ct);
            return bytes is null ? null : JsonSerializer.Deserialize<SubjectEntitlements>(bytes, AuthzJsonContracts.Options);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Entitlements cache read failed");
            return null;
        }
    }

    /// <summary>A failed write is only logged, except for cache delivery, where the token would point at nothing.</summary>
    private async Task WriteAsync(string key, SubjectEntitlements value, AccessProfile profile, CancellationToken ct, bool required = false)
    {
        try
        {
            await cache.SetAsync(key, JsonSerializer.SerializeToUtf8Bytes(value, AuthzJsonContracts.Options),
                new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(profile.CacheSeconds) }, ct);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested && !required)
        {
            logger.LogWarning(ex, "Entitlements cache write failed");
        }
    }
}
