using System.Diagnostics;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Nexid.Authz.Abac.Domain;
using Nexid.Authz;
using Nexid.Authz.Contracts;
using Nexid.Authz.Diagnostics;
using Nexid.Authz.Expressions;
using Nexid.Authz.SharedKernel;

namespace Nexid.Authz.Abac.Application.Services;

/// <summary>
/// Policy decision for the ABAC engine. Builds the variables policies read — <c>subject</c>, <c>resource</c>,
/// <c>action</c>, <c>context</c>, <c>env</c> — from the request, the attribute store and, only when a policy reads them,
/// <c>subject.groups</c> (Groups service) and <c>subject.roles</c> (RBAC service).
/// </summary>
public sealed class AbacEngineServices(AbacSnapshotsServices snapshots, ISubjectFactsClientContracts facts, TimeProvider time, ILogger<AbacEngineServices> logger)
{
    public async Task<(EngineDecisionContracts Decision, AbacResult Result, Dictionary<string, object?> Variables)> EvaluateAsync(
        EngineCheckRequestContracts request, Func<IReadOnlyList<CompiledPolicy>, IReadOnlyList<CompiledPolicy>>? adjust, CancellationToken ct)
    {
        var started = Stopwatch.GetTimestamp();
        var (snapshot, revision) = await snapshots.PoliciesAsync(request.Consistency, ct);
        var applicable = snapshot.Applicable(request.Resource.Type, request.Action.Name);
        if (adjust is not null) applicable = adjust(applicable).Where(p => p.Targets(request.Resource.Type, request.Action.Name)).ToList();

        Dictionary<string, object?> variables = [];
        AbacResult result;
        if (applicable.Count == 0)
        {
            result = new AbacResult(Effect.NotApplicable, "No ABAC policy targets this request.", [], [], [], []);
        }
        else
        {
            variables = await VariablesAsync(request, applicable, revision, ct);
            result = AbacEvaluator.Evaluate(applicable, snapshot.Algorithm, new EvaluationContext(variables, time.GetUtcNow()), request.Explain);
        }

        var decision = new EngineDecisionContracts(ServiceNames.Abac, result.Effect, result.Reason, result.Matched, revision,
            result.Obligations.Count == 0 ? null : result.Obligations.Select(o => new ObligationContracts(o.Id, Parse(o.ArgumentsJson), o.Advice)).ToList(),
            request.Explain ? result.Trace : null);
        AuthzActivityDiagnostics.RecordCheck(ServiceNames.Abac, result.Effect.ToString(), Stopwatch.GetElapsedTime(started).TotalMilliseconds);
        return (decision, result, variables);
    }

    private async Task<Dictionary<string, object?>> VariablesAsync(EngineCheckRequestContracts request, IReadOnlyList<CompiledPolicy> policies, long revision,
        CancellationToken ct)
    {
        bool Reads(string path) => policies.Any(p => p.Reads(path));
        var subjectKey = request.Subject.Key.ToString();
        var resourceKey = $"{request.Resource.Type}:{request.Resource.Id}";
        var scope = ResourceScopeContracts.Of(request.Resource);

        // Stored attributes are defaults; attributes in the request win.
        var subject = Reads("subject") ? new Dictionary<string, object?>(await snapshots.AttributesAsync(subjectKey, revision, ct), StringComparer.Ordinal) : [];
        foreach (var (k, v) in Values.FromJson(request.Subject.Properties)) subject[k] = v;
        subject["type"] = request.Subject.Type;
        subject["id"] = request.Subject.Id;

        IReadOnlyList<string>? groups = request.Facts?.Groups;
        if (groups is null && (Reads("subject.groups") || Reads("subject.roles")) && request.Subject.Type != SubjectKey.Group)
            groups = await TryAsync(() => facts.GroupsOfAsync(request.Subject.Key, request.Subject.Properties, ct), "groups", request.Subject.Key);
        if (groups is not null && !subject.ContainsKey("groups")) subject["groups"] = groups.Cast<object?>().ToList();
        if (Reads("subject.roles") && !subject.ContainsKey("roles"))
        {
            var roles = request.Facts?.Roles ?? await TryAsync(() => facts.RolesOfAsync(request.Subject.Key, groups ?? [], scope, ct), "roles", request.Subject.Key);
            if (roles is not null) subject["roles"] = roles.Cast<object?>().ToList();
        }

        var resource = Reads("resource") ? new Dictionary<string, object?>(await snapshots.AttributesAsync(resourceKey, revision, ct), StringComparer.Ordinal) : [];
        foreach (var (k, v) in Values.FromJson(request.Resource.Properties)) resource[k] = v;
        resource["type"] = request.Resource.Type;
        resource["id"] = request.Resource.Id;
        resource["scope"] = scope;

        var action = new Dictionary<string, object?>(Values.FromJson(request.Action.Properties), StringComparer.Ordinal) { ["name"] = request.Action.Name };
        var now = time.GetUtcNow();
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["subject"] = subject,
            ["resource"] = resource,
            ["action"] = action,
            ["context"] = Values.FromJson(request.Context),
            ["env"] = new Dictionary<string, object?>(StringComparer.Ordinal) { ["now"] = now, ["revision"] = (decimal)revision },
        };
    }

    /// <summary>A fact that cannot be fetched stays missing, so conditions that read it are Indeterminate (fail closed).</summary>
    private async Task<IReadOnlyList<string>?> TryAsync(Func<Task<IReadOnlyList<string>>> fetch, string what, SubjectKey subject)
    {
        try { return await fetch(); }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Could not resolve {What} of {Subject}; conditions reading them will be indeterminate", what, subject);
            return null;
        }
    }

    private static Dictionary<string, JsonElement>? Parse(string? json) =>
        string.IsNullOrWhiteSpace(json) ? null : JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(json);
}
