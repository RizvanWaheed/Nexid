using System.Text.Json;
using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Decision.Application.Contracts;
using Nexid.Authz.Decision.Application.Services;
using Nexid.Authz.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Authz.Decision.Application.Features.Evaluation;

/// <summary>POST <c>/access/v1/evaluation</c>: AuthZEN access evaluation.</summary>
public sealed record EvaluateQueryEvaluation(EvaluationRequestContracts Request) : IQueryCqrs<EvaluationResponseContracts>;

/// <summary>POST <c>/access/v1/evaluations</c>: AuthZEN batch with defaults and evaluation semantics.</summary>
public sealed record EvaluationsQueryEvaluation(EvaluationsRequestContracts Request) : IQueryCqrs<EvaluationsResponseContracts>;

/// <summary>POST <c>/v1/decision/explain</c>: the decision with every engine's answer and trace (never cached).</summary>
public sealed record ExplainQueryEvaluation(EvaluationRequestContracts Request) : IQueryCqrs<ExplainResponseContracts>;

/// <summary>GET <c>/.well-known/authzen-configuration</c>.</summary>
public sealed record AuthZenConfigurationQueryEvaluation(string BaseUrl) : IQueryCqrs<AuthZenConfigurationContracts>;

internal static class EvaluationsEvaluation
{
    public const int MaxEvaluations = 200;

    public static EngineCheckRequestContracts ToEngineRequest(EvaluationRequestContracts r, bool explain = false) =>
        EngineRequestsContracts.Validate(new EngineCheckRequestContracts(r.Subject!, r.Action!, r.Resource!, r.Context, null, r.Options?.Consistency, explain));

    public static EvaluationResponseContracts Respond(DecisionOutcomeServices o) => new(o.Allowed, new DecisionContextContracts(
        Id: System.Diagnostics.Activity.Current?.TraceId.ToString(),
        ReasonAdmin: new Dictionary<string, string> { ["en"] = $"{EffectNamesServices.Of(o.Effect)} by {o.Binding.Name} ({o.Binding.Algorithm}): {o.Summary}" },
        Binding: o.Binding.Name,
        Obligations: o.Obligations is { Count: > 0 } ob ? ob : null));

    /// <summary>Entry fields override the defaults; contexts are merged key by key (entry wins).</summary>
    public static EvaluationRequestContracts Merge(EvaluationsRequestContracts defaults, EvaluationRequestContracts entry) => new(
        entry.Subject ?? defaults.Subject,
        entry.Action ?? defaults.Action,
        entry.Resource ?? defaults.Resource,
        MergeContext(defaults.Context, entry.Context),
        new EvaluationOptionsContracts(Consistency: entry.Options?.Consistency ?? defaults.Options?.Consistency));

    private static Dictionary<string, JsonElement>? MergeContext(Dictionary<string, JsonElement>? a, Dictionary<string, JsonElement>? b)
    {
        if (a is null) return b;
        if (b is null) return a;
        var merged = new Dictionary<string, JsonElement>(a, StringComparer.Ordinal);
        foreach (var (k, v) in b) merged[k] = v;
        return merged;
    }
}

public sealed class EvaluateQueryHandlerEvaluation(PolicyDecisionPointServices pdp) : IQueryHandlerCqrs<EvaluateQueryEvaluation, EvaluationResponseContracts>
{
    public async Task<EvaluationResponseContracts> HandleAsync(EvaluateQueryEvaluation query, CancellationToken ct) =>
        EvaluationsEvaluation.Respond(await pdp.DecideAsync(EvaluationsEvaluation.ToEngineRequest(query.Request), ct));
}

/// <summary>
/// Evaluations run in order. <c>execute_all</c> (default) answers every entry; <c>deny_on_first_deny</c> and
/// <c>permit_on_first_permit</c> stop after the first such decision (the response is shorter than the request).
/// An invalid entry yields <c>decision:false</c> with an error in its context instead of failing the batch.
/// </summary>
public sealed class EvaluationsQueryHandlerEvaluation(PolicyDecisionPointServices pdp) : IQueryHandlerCqrs<EvaluationsQueryEvaluation, EvaluationsResponseContracts>
{
    public async Task<EvaluationsResponseContracts> HandleAsync(EvaluationsQueryEvaluation query, CancellationToken ct)
    {
        var r = query.Request;
        var semantic = r.Options?.EvaluationsSemantic ?? EvaluationSemanticsContracts.ExecuteAll;
        if (semantic is not (EvaluationSemanticsContracts.ExecuteAll or EvaluationSemanticsContracts.DenyOnFirstDeny or EvaluationSemanticsContracts.PermitOnFirstPermit))
            throw new DomainValidationExceptionDomain("options.evaluations_semantic must be execute_all, deny_on_first_deny or permit_on_first_permit.");

        // Without an evaluations array the request is a single evaluation (AuthZEN §7.1).
        IReadOnlyList<EvaluationRequestContracts> entries = r.Evaluations is { Count: > 0 } list ? list : [new EvaluationRequestContracts(null, null, null)];
        if (entries.Count > EvaluationsEvaluation.MaxEvaluations) throw new DomainValidationExceptionDomain($"At most {EvaluationsEvaluation.MaxEvaluations} evaluations per request.");

        var results = new List<EvaluationResponseContracts>(entries.Count);
        foreach (var entry in entries)
        {
            EvaluationResponseContracts response;
            try
            {
                response = EvaluationsEvaluation.Respond(await pdp.DecideAsync(EvaluationsEvaluation.ToEngineRequest(EvaluationsEvaluation.Merge(r, entry)), ct));
            }
            catch (DomainValidationExceptionDomain ex)
            {
                response = new EvaluationResponseContracts(false, new DecisionContextContracts(null, null, Error: ex.Message));
            }
            results.Add(response);
            if (semantic == EvaluationSemanticsContracts.DenyOnFirstDeny && !response.Decision) break;
            if (semantic == EvaluationSemanticsContracts.PermitOnFirstPermit && response.Decision) break;
        }
        return new EvaluationsResponseContracts(results);
    }
}

public sealed class ExplainQueryHandlerEvaluation(PolicyDecisionPointServices pdp) : IQueryHandlerCqrs<ExplainQueryEvaluation, ExplainResponseContracts>
{
    public async Task<ExplainResponseContracts> HandleAsync(ExplainQueryEvaluation query, CancellationToken ct)
    {
        var o = await pdp.DecideAsync(EvaluationsEvaluation.ToEngineRequest(query.Request, explain: true), ct);
        return new ExplainResponseContracts(o.Allowed, o.Effect, o.Binding.Name, o.Binding.Algorithm, o.Engines, o.Facts, o.ConfigRevision, Math.Round(o.DurationMs, 2));
    }
}

public sealed class AuthZenConfigurationQueryHandlerEvaluation : IQueryHandlerCqrs<AuthZenConfigurationQueryEvaluation, AuthZenConfigurationContracts>
{
    public Task<AuthZenConfigurationContracts> HandleAsync(AuthZenConfigurationQueryEvaluation query, CancellationToken ct)
    {
        var b = query.BaseUrl.TrimEnd('/');
        return Task.FromResult(new AuthZenConfigurationContracts(b, b + "/access/v1/evaluation", b + "/access/v1/evaluations"));
    }
}
