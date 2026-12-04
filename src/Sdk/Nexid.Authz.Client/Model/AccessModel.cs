using System.Text.Json;
using System.Text.Json.Serialization;

namespace Nexid.Authz.Client;

// AuthZEN 1.0 messages, as sent to /access/v1/evaluation(s).

public sealed record SubjectModel(string Type, string Id, Dictionary<string, object?>? Properties = null)
{
    public static SubjectModel User(string id, Dictionary<string, object?>? properties = null) => new("user", id, properties);
}

public sealed record ResourceModel(string Type, string Id, Dictionary<string, object?>? Properties = null);

public sealed record AccessActionModel(string Name, Dictionary<string, object?>? Properties = null);

/// <summary><c>minimize_latency</c> (default), <c>at_least_as_fresh</c> (with the revision returned by a write) or <c>fully_consistent</c>.</summary>
public sealed record ConsistencyModel(
    [property: JsonPropertyName("mode")] string Mode = "minimize_latency",
    [property: JsonPropertyName("atLeastRevision")] long? AtLeastRevision = null)
{
    public static ConsistencyModel AtLeastAsFresh(long revision) => new("at_least_as_fresh", revision);
    public static ConsistencyModel Full { get; } = new("fully_consistent");
}

public sealed record EvaluationOptionsModel(
    [property: JsonPropertyName("evaluations_semantic")] string? EvaluationsSemantic = null,
    [property: JsonPropertyName("consistency")] ConsistencyModel? Consistency = null);

public sealed record AccessRequestModel(
    SubjectModel? Subject,
    AccessActionModel? Action,
    ResourceModel? Resource,
    Dictionary<string, object?>? Context = null,
    EvaluationOptionsModel? Options = null);

public sealed record ObligationModel(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("arguments")] Dictionary<string, JsonElement>? Arguments = null,
    [property: JsonPropertyName("advice")] bool Advice = false);

public sealed record DecisionContextModel(
    [property: JsonPropertyName("id")] string? Id = null,
    [property: JsonPropertyName("reason_admin")] Dictionary<string, string>? ReasonAdmin = null,
    [property: JsonPropertyName("binding")] string? Binding = null,
    [property: JsonPropertyName("obligations")] IReadOnlyList<ObligationModel>? Obligations = null,
    [property: JsonPropertyName("error")] string? Error = null);

public sealed record AccessDecisionModel(
    [property: JsonPropertyName("decision")] bool Decision,
    [property: JsonPropertyName("context")] DecisionContextModel? Context = null)
{
    public static AccessDecisionModel Denied(string reason) => new(false, new DecisionContextModel(Error: reason));
}

public sealed record BatchAccessRequestModel(
    SubjectModel? Subject,
    AccessActionModel? Action,
    ResourceModel? Resource,
    IReadOnlyList<AccessRequestModel> Evaluations,
    Dictionary<string, object?>? Context = null,
    EvaluationOptionsModel? Options = null);

public sealed record BatchAccessResponseModel([property: JsonPropertyName("evaluations")] IReadOnlyList<AccessDecisionModel> Evaluations);
