using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Nexid.Authz.Contracts;
using Nexid.Authz.Diagnostics;
using Nexid.Authz.Security;
using Nexid.Authz.Tenancy;
using Nexid.Authz.Decision.Application.Abstractions;
using Nexid.Authz.Decision.Domain;
using Nexid.Authz.SharedKernel;
using Nexid.Common.Deployment;

namespace Nexid.Authz.Decision.Application.Services;

/// <summary>Result of one decision, with everything needed to answer, explain and log it.</summary>
public sealed record DecisionOutcomeServices(
    bool Allowed,
    Effect Effect,
    ResolvedBinding Binding,
    IReadOnlyList<EngineDecisionContracts> Engines,
    SubjectFactsContracts? Facts,
    long ConfigRevision,
    bool Cached,
    double DurationMs)
{
    /// <summary>Obligations of the engines whose effect equals the final one (Permit → permit obligations, Deny → deny obligations).</summary>
    public IReadOnlyList<ObligationContracts> Obligations =>
        Engines.Where(e => e.Effect == (Allowed ? Effect.Permit : Effect.Deny)).SelectMany(e => e.Obligations ?? []).ToList();

    public string Summary => string.Join("; ", Engines.Select(e =>
        $"{e.Engine}={EffectNamesServices.Of(e.Effect)}" + (e.Matched is { Count: > 0 } m ? $"({string.Join(",", m.Take(3))})" : e.Reason is { } r ? $"({Truncate(r, 120)})" : "")));

    private static string Truncate(string s, int n) => s.Length <= n ? s : s[..n] + "…";
}

public static class EffectNamesServices
{
    public static string Of(Effect e) => e switch
    {
        Effect.Permit => "permit",
        Effect.Deny => "deny",
        Effect.Indeterminate => "indeterminate",
        _ => "not_applicable",
    };
}

/// <summary>
/// The policy decision point: picks the binding for the request, resolves subject facts once, asks the bound engines in
/// parallel, combines their effects with the binding's algorithm and fails closed (only Permit allows; NotApplicable and
/// Indeterminate deny). Permit/Deny results may be cached for <see cref="DecisionSettings.CacheSeconds"/>.
/// </summary>
public sealed class PolicyDecisionPointServices(
    DecisionSnapshotsServices snapshots,
    IEngineClientAbstractions engines,
    ISubjectFactsClientContracts facts,
    IDistributedCache cache,
    IDecisionLogAbstractions log,
    ITenantContextTenancy tenant,
    ICallerSecurity caller,
    TimeProvider time,
    DeployedModulesDeployment modules,
    ILogger<PolicyDecisionPointServices> logger)
{
    /// <summary>Engines that use the subject's groups and would otherwise each ask the Groups service.</summary>
    private static readonly HashSet<string> GroupConsumers = ["rbac", "abac"];

    public async Task<DecisionOutcomeServices> DecideAsync(EngineCheckRequestContracts request, CancellationToken ct)
    {
        var started = Stopwatch.GetTimestamp();
        using var activity = AuthzActivityDiagnostics.Source.StartActivity("authz.decide");
        activity?.SetTag("authz.resource_type", request.Resource.Type);
        activity?.SetTag("authz.action", request.Action.Name);

        var (config, configRevision) = await snapshots.ConfigAsync(request.Consistency, ct);
        var resolved = BindingResolver.Resolve(config.Bindings, config.Settings, request.Resource.Type, request.Action.Name);
        // Models the tenant has not enabled never speak, whatever the bindings say (no engine left → NotApplicable → deny).
        var binding = resolved with { Engines = resolved.Engines.Where(config.Profile.Enabled).ToList() };
        activity?.SetTag("authz.binding", binding.Name);

        var cacheable = config.Settings.CacheSeconds > 0 && !request.Explain && request.Consistency?.BypassCache != true;
        var cacheKey = cacheable ? CacheKey(request, configRevision) : null;
        if (cacheKey is not null && await TryCachedAsync(cacheKey, ct) is { } hit)
        {
            AuthzActivityDiagnostics.Cache.Add(1, new KeyValuePair<string, object?>("engine", "decision"), new KeyValuePair<string, object?>("result", "hit"));
            var cached = new DecisionOutcomeServices(hit.Allowed, hit.Effect, binding, hit.Engines, null, configRevision, true, Elapsed(started));
            Record(request, cached, config.Settings);
            return cached;
        }

        var subjectFacts = request.Facts ?? await ResolveFactsAsync(request, binding, ct);
        var engineRequest = request with { Facts = subjectFacts };
        var decisions = await Task.WhenAll(binding.Engines.Select(name => AskAsync(name, engineRequest, ct)));

        var effect = binding.Engines.Count == 0 ? Effect.NotApplicable : Combining.Combine(binding.Algorithm, decisions.Select(d => d.Effect));
        var outcome = new DecisionOutcomeServices(effect == Effect.Permit, effect, binding, decisions, subjectFacts, configRevision, false, Elapsed(started));
        activity?.SetTag("authz.effect", EffectNamesServices.Of(effect));
        AuthzActivityDiagnostics.RecordCheck("decision", EffectNamesServices.Of(effect), outcome.DurationMs);

        if (cacheKey is not null && effect is Effect.Permit or Effect.Deny && decisions.All(d => d.Effect != Effect.Indeterminate))
        {
            AuthzActivityDiagnostics.Cache.Add(1, new KeyValuePair<string, object?>("engine", "decision"), new KeyValuePair<string, object?>("result", "miss"));
            await StoreAsync(cacheKey, outcome, config.Settings.CacheSeconds, ct);
        }
        Record(request, outcome, config.Settings);
        return outcome;
    }

    private async Task<SubjectFactsContracts?> ResolveFactsAsync(EngineCheckRequestContracts request, ResolvedBinding binding, CancellationToken ct)
    {
        if (!binding.Engines.Any(GroupConsumers.Contains)) return null;
        // Groups not deployed (Nexid:Modules): the subject has no groups; engines evaluate direct assignments only.
        if (!modules.IsDeployed(ServiceNames.Host(ServiceNames.Groups))) return new SubjectFactsContracts(Groups: []);
        try
        {
            var groups = await facts.GroupsOfAsync(request.Subject.Key, request.Subject.Properties, ct);
            return new SubjectFactsContracts(Groups: groups);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            // Engines resolve groups themselves (and report Indeterminate if they cannot).
            logger.LogWarning(ex, "Group facts unavailable for {Subject}; engines will resolve them", request.Subject.Key);
            return null;
        }
    }

    private async Task<EngineDecisionContracts> AskAsync(string engine, EngineCheckRequestContracts request, CancellationToken ct)
    {
        var started = Stopwatch.GetTimestamp();
        try
        {
            var decision = await engines.CheckAsync(engine, request, ct);
            return decision with { Engine = engine };
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Engine {Engine} failed after {Ms:F0} ms", engine, Elapsed(started));
            return EngineDecisionContracts.Indeterminate(engine, $"Engine unavailable: {ex.GetType().Name}");
        }
    }

    private void Record(EngineCheckRequestContracts request, DecisionOutcomeServices outcome, DecisionSettings settings)
    {
        if (settings.Logging == DecisionLogMode.Off || (settings.Logging == DecisionLogMode.Denies && outcome.Allowed)) return;
        log.Enqueue(new DecisionRecord
        {
            TenantId = tenant.Require(),
            At = time.GetUtcNow(),
            Subject = request.Subject.Key.ToString(),
            Action = request.Action.Name,
            Resource = $"{request.Resource.Type}:{request.Resource.Id}",
            Allowed = outcome.Allowed,
            Effect = outcome.Effect,
            Binding = outcome.Binding.Name,
            Engines = outcome.Summary.Length > 2000 ? outcome.Summary[..2000] : outcome.Summary,
            Caller = caller.Id,
            DurationMs = Math.Round(outcome.DurationMs, 2),
            Cached = outcome.Cached,
            TraceId = Activity.Current?.TraceId.ToString(),
        });
    }

    // Cache entries are keyed by tenant, configuration revision and a hash of the whole request (subject, action,
    // resource, properties, context, facts). Engine data changes are bounded by the TTL, not the key.
    private string CacheKey(EngineCheckRequestContracts request, long configRevision)
    {
        var json = JsonSerializer.SerializeToUtf8Bytes(request with { Consistency = null, Explain = false }, AuthzJsonContracts.Options);
        return $"authz:dec:{tenant.Require()}:{configRevision}:{Convert.ToHexString(SHA256.HashData(json))}";
    }

    private sealed record CachedDecision(bool Allowed, Effect Effect, IReadOnlyList<EngineDecisionContracts> Engines);

    private async Task<CachedDecision?> TryCachedAsync(string key, CancellationToken ct)
    {
        try
        {
            var bytes = await cache.GetAsync(key, ct);
            return bytes is null ? null : JsonSerializer.Deserialize<CachedDecision>(bytes, AuthzJsonContracts.Options);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            logger.LogDebug(ex, "Decision cache read failed");
            return null;
        }
    }

    private async Task StoreAsync(string key, DecisionOutcomeServices outcome, int seconds, CancellationToken ct)
    {
        try
        {
            var value = JsonSerializer.SerializeToUtf8Bytes(new CachedDecision(outcome.Allowed, outcome.Effect,
                outcome.Engines.Select(e => e with { Trace = null }).ToList()), AuthzJsonContracts.Options);
            await cache.SetAsync(key, value, new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(seconds) }, ct);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            logger.LogDebug(ex, "Decision cache write failed");
        }
    }

    private static double Elapsed(long started) => Stopwatch.GetElapsedTime(started).TotalMilliseconds;
}
