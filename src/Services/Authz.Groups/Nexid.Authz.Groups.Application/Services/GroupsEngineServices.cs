using System.Diagnostics;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Nexid.Authz;
using Nexid.Authz.Contracts;
using Nexid.Authz.Diagnostics;
using Nexid.Authz.Expressions;
using Nexid.Authz.Groups.Domain;
using Nexid.Authz.SharedKernel;

namespace Nexid.Authz.Groups.Application.Services;

/// <summary>Group membership resolution and the group-based (GBAC) check.</summary>
public sealed class GroupsEngineServices(GroupsSnapshotsServices snapshots, IOptions<GroupsOptionsServices> options, TimeProvider time)
{
    public async Task<(IReadOnlyList<GroupPath> Groups, GroupGraph Graph, long Revision)> ResolveAsync(SubjectKey subject,
        Dictionary<string, JsonElement>? properties, ConsistencyContracts? consistency, List<string>? trace, CancellationToken ct)
    {
        var (graph, revision) = await snapshots.GraphAsync(consistency, ct);
        var key = subject.ToString();
        var direct = await snapshots.DirectAsync(key, revision, ct);
        var attributes = Values.FromJson(properties);
        IReadOnlyCollection<string>? claimed = null;
        if (options.Value.TrustClaimedGroups && properties is not null && properties.TryGetValue("groups", out var g) && g.ValueKind == JsonValueKind.Array)
            claimed = g.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString()!).ToList();
        var groups = graph.Closure(key, direct, attributes, time.GetUtcNow(), claimed, trace);
        return (groups, graph, revision);
    }

    public async Task<EngineDecisionContracts> EvaluateAsync(EngineCheckRequestContracts request, CancellationToken ct)
    {
        var started = Stopwatch.GetTimestamp();
        var trace = request.Explain ? new List<string>() : null;
        var (groups, graph, revision) = await ResolveAsync(request.Subject.Key, request.Subject.Properties, request.Consistency, trace, ct);
        var result = graph.Evaluate(groups, request.Resource.Type, request.Action.Name, ResourceScopeContracts.Of(request.Resource), time.GetUtcNow(), trace);
        AuthzActivityDiagnostics.RecordCheck(ServiceNames.Groups, result.Effect.ToString(), Stopwatch.GetElapsedTime(started).TotalMilliseconds);
        return new EngineDecisionContracts(ServiceNames.Groups, result.Effect, result.Reason, result.Matched, revision, Trace: request.Explain ? result.Trace : null);
    }
}
