using System.Diagnostics;
using System.Text.Json;
using Nexid.Authz;
using Nexid.Authz.Contracts;
using Nexid.Authz.Diagnostics;
using Nexid.Authz.Rebac.Domain;
using Nexid.Authz.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Authz.Rebac.Application.Services;

/// <summary>
/// ReBAC checks. In the AuthZEN mapping the resource is the object, <c>action.name</c> is the relation or permission
/// and the subject is the user (or a userset when <c>subject.properties.relation</c> is set). Contextual tuples can
/// be passed as <c>context.tuples</c>. A missing relationship is NotApplicable (ReBAC grants, it does not deny).
/// </summary>
public sealed class RebacEngineServices(RebacSnapshotsServices snapshots)
{
    public const int MaxContextualTuples = 100;

    public async Task<(CheckResult Result, long Revision)> CheckAsync(string resourceType, string resourceId, string permission, SubjectRef subject,
        ConsistencyContracts? consistency, IReadOnlyList<TupleKey>? contextual, bool explain, CancellationToken ct)
    {
        var (schema, revision) = await snapshots.SchemaAsync(consistency, ct);
        if (contextual is { Count: > 0 })
        {
            if (contextual.Count > MaxContextualTuples) throw new DomainValidationExceptionDomain($"At most {MaxContextualTuples} contextual tuples.");
            foreach (var t in contextual) TupleRules.Ensure(schema, t);
        }
        ITupleReader reader = snapshots.ReaderAt(revision);
        if (contextual is { Count: > 0 }) reader = new ContextualTupleReaderServices(reader, contextual);
        var result = await new Checker(schema, reader).CheckAsync(resourceType, resourceId, permission, subject, explain, ct);
        return (result, revision);
    }

    public async Task<EngineDecisionContracts> EvaluateAsync(EngineCheckRequestContracts request, CancellationToken ct)
    {
        var started = Stopwatch.GetTimestamp();
        var decision = await DecideAsync(request, ct);
        AuthzActivityDiagnostics.RecordCheck(ServiceNames.Rebac, decision.Effect.ToString(), Stopwatch.GetElapsedTime(started).TotalMilliseconds);
        return decision;
    }

    private async Task<EngineDecisionContracts> DecideAsync(EngineCheckRequestContracts request, CancellationToken ct)
    {
        var (schema, revision) = await snapshots.SchemaAsync(request.Consistency, ct);
        var permission = request.Action.Name;
        var type = schema.Find(request.Resource.Type);
        if (type is null) return EngineDecisionContracts.NotApplicable(ServiceNames.Rebac, $"'{request.Resource.Type}' is not in the ReBAC schema.", revision);
        if (!Identifiers.IsType(permission) || !type.Has(permission))
            return EngineDecisionContracts.NotApplicable(ServiceNames.Rebac, $"'{request.Resource.Type}' has no relation or permission '{permission}'.", revision);

        var subject = new SubjectRef(request.Subject.Type, request.Subject.Id,
            request.Subject.Properties is { } p && p.TryGetValue("relation", out var r) && r.ValueKind == JsonValueKind.String ? r.GetString() : null);
        var contextual = ContextualTuples(request.Context);
        try
        {
            var (result, rev) = await CheckAsync(request.Resource.Type, request.Resource.Id, permission, subject,
                request.Consistency, contextual, request.Explain, ct);
            var target = $"{request.Resource.Type}:{request.Resource.Id}#{permission}";
            return result.Allowed
                ? new EngineDecisionContracts(ServiceNames.Rebac, Effect.Permit, $"{subject} is in {target} via {string.Join(" → ", result.Path)}.",
                    result.Path, rev, Trace: request.Explain ? result.Trace : null)
                : new EngineDecisionContracts(ServiceNames.Rebac, Effect.NotApplicable, $"No relationship gives {subject} {target}.", [], rev,
                    Trace: request.Explain ? result.Trace : null);
        }
        catch (CheckLimitException ex)
        {
            return EngineDecisionContracts.Indeterminate(ServiceNames.Rebac, ex.Message);
        }
    }

    public static IReadOnlyList<TupleKey>? ContextualTuples(Dictionary<string, JsonElement>? context)
    {
        if (context is null || !context.TryGetValue("tuples", out var tuples) || tuples.ValueKind != JsonValueKind.Array) return null;
        return tuples.EnumerateArray().Where(t => t.ValueKind == JsonValueKind.String).Select(t => TupleKey.Parse(t.GetString()!)).ToList();
    }
}
