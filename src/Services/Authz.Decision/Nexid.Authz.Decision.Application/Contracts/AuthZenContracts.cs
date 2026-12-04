using System.Text.Json;
using System.Text.Json.Serialization;
using Nexid.Authz.Contracts;
using Nexid.Authz.SharedKernel;

namespace Nexid.Authz.Decision.Application.Contracts;

// OpenID AuthZEN Authorization API 1.0: Access Evaluation (§6), Access Evaluations (§7) and PDP metadata (§9).
// "options" on a single evaluation is a Nexid extension (consistency token); standard clients never send it.

/// <summary><c>{"subject":{…},"action":{…},"resource":{…},"context":{…}}</c>.</summary>
public sealed record EvaluationRequestContracts(
    AccessSubjectContracts? Subject,
    AccessActionContracts? Action,
    AccessResourceContracts? Resource,
    Dictionary<string, JsonElement>? Context = null,
    EvaluationOptionsContracts? Options = null);

public sealed record EvaluationOptionsContracts(
    [property: JsonPropertyName("evaluations_semantic")] string? EvaluationsSemantic = null,
    ConsistencyContracts? Consistency = null);

/// <summary><c>{"decision":true,"context":{…}}</c>.</summary>
public sealed record EvaluationResponseContracts(bool Decision, DecisionContextContracts? Context = null);

/// <summary>Response context: why, which binding, revision and obligations for the enforcement point.</summary>
public sealed record DecisionContextContracts(
    [property: JsonPropertyName("id")] string? Id,
    [property: JsonPropertyName("reason_admin")] Dictionary<string, string>? ReasonAdmin,
    [property: JsonPropertyName("binding")] string? Binding = null,
    [property: JsonPropertyName("obligations")] IReadOnlyList<ObligationContracts>? Obligations = null,
    [property: JsonPropertyName("error")] string? Error = null);

/// <summary>Defaults at the top level, one entry per evaluation (entries override the defaults; contexts are merged).</summary>
public sealed record EvaluationsRequestContracts(
    AccessSubjectContracts? Subject,
    AccessActionContracts? Action,
    AccessResourceContracts? Resource,
    Dictionary<string, JsonElement>? Context,
    IReadOnlyList<EvaluationRequestContracts>? Evaluations,
    EvaluationOptionsContracts? Options = null);

public sealed record EvaluationsResponseContracts(IReadOnlyList<EvaluationResponseContracts> Evaluations);

/// <summary><c>/.well-known/authzen-configuration</c>.</summary>
public sealed record AuthZenConfigurationContracts(
    [property: JsonPropertyName("policy_decision_point")] string PolicyDecisionPoint,
    [property: JsonPropertyName("access_evaluation_endpoint")] string AccessEvaluationEndpoint,
    [property: JsonPropertyName("access_evaluations_endpoint")] string AccessEvaluationsEndpoint);

/// <summary>Full account of one decision (POST <c>/v1/decision/explain</c>).</summary>
public sealed record ExplainResponseContracts(
    bool Decision,
    Effect Effect,
    string Binding,
    CombiningAlgorithm Algorithm,
    IReadOnlyList<EngineDecisionContracts> Engines,
    SubjectFactsContracts? Facts,
    long ConfigRevision,
    double DurationMs);

public static class EvaluationSemanticsContracts
{
    public const string ExecuteAll = "execute_all";
    public const string DenyOnFirstDeny = "deny_on_first_deny";
    public const string PermitOnFirstPermit = "permit_on_first_permit";
}
