using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Nexid.Authz;
using Nexid.Authz.Contracts;
using Nexid.Authz.Diagnostics;
using Nexid.Authz.SharedKernel;
using Nexid.Authz.Rbac.Domain;

namespace Nexid.Authz.Rbac.Application.Services;

/// <summary>Answers check requests for the RBAC engine (internal and public check endpoints share it).</summary>
public sealed class RbacEngineServices(RbacSnapshotsServices snapshots, ISubjectFactsClientContracts facts, TimeProvider time, ILogger<RbacEngineServices> logger)
{
    public async Task<EngineDecisionContracts> EvaluateAsync(EngineCheckRequestContracts request, CancellationToken ct)
    {
        var started = Stopwatch.GetTimestamp();
        var (graph, revision) = await snapshots.GraphAsync(request.Consistency, ct);
        var subject = request.Subject.Key.ToString();
        var scope = ResourceScopeContracts.Of(request.Resource);
        var now = time.GetUtcNow();

        var (groups, groupsFailed) = await GroupsAsync(request, ct);
        var subjects = new List<string> { subject };
        subjects.AddRange(groups.Select(g => $"{SubjectKey.Group}:{g}"));

        var assignments = await snapshots.AssignmentsAsync(subjects, revision, ct);
        var result = RbacEvaluator.Evaluate(graph, assignments, subjects, request.Resource.Type, request.Action.Name, scope, now, request.Explain);

        var decision = result.Effect == Effect.NotApplicable && groupsFailed
            ? new EngineDecisionContracts(ServiceNames.Rbac, Effect.Indeterminate, "Group memberships could not be resolved; " + result.Reason, Revision: revision)
            : new EngineDecisionContracts(ServiceNames.Rbac, result.Effect, result.Reason, result.Matched, revision, Trace: request.Explain ? result.Trace : null);
        AuthzActivityDiagnostics.RecordCheck(ServiceNames.Rbac, decision.Effect.ToString(), Stopwatch.GetElapsedTime(started).TotalMilliseconds);
        return decision;
    }

    private async Task<(IReadOnlyList<string> Groups, bool Failed)> GroupsAsync(EngineCheckRequestContracts request, CancellationToken ct)
    {
        if (request.Facts?.Groups is { } known) return (known, false);
        if (request.Subject.Type == SubjectKey.Group) return ([], false);
        try
        {
            return (await facts.GroupsOfAsync(request.Subject.Key, request.Subject.Properties, ct), false);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Groups of {Subject} could not be resolved; evaluating direct assignments only", request.Subject.Key);
            return ([], true);
        }
    }
}
