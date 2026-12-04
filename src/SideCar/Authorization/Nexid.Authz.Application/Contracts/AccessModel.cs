using System.Text.Json;
using Nexid.Authz.SharedKernel;

namespace Nexid.Authz.Contracts;

// The access request has the shape of the OpenID AuthZEN Authorization API 1.0 (subject, action, resource, context),
// so the decision point can pass it to every engine unchanged.

/// <summary>Who asks: <c>{"type":"user","id":"7c1e…","properties":{"department":"sales"}}</c>.</summary>
public sealed record AccessSubjectContracts(string Type, string Id, Dictionary<string, JsonElement>? Properties = null)
{
    public SubjectKey Key => new(Type, Id);
}

/// <summary>What is acted on: <c>{"type":"document","id":"q3-report","properties":{"owner":"…","scope":"/org/acme/finance"}}</c>.</summary>
public sealed record AccessResourceContracts(string Type, string Id, Dictionary<string, JsonElement>? Properties = null);

/// <summary>What is done: <c>{"name":"read"}</c>.</summary>
public sealed record AccessActionContracts(string Name, Dictionary<string, JsonElement>? Properties = null);

/// <summary>
/// How fresh the data behind a decision must be. <c>minimize_latency</c> (default) may use caches;
/// <c>at_least_as_fresh</c> requires the engine revision to be ≥ <see cref="AtLeastRevision"/> (a token returned by a write);
/// <c>fully_consistent</c> bypasses every cache.
/// </summary>
public sealed record ConsistencyContracts(string Mode = ConsistencyContracts.MinimizeLatency, long? AtLeastRevision = null)
{
    public const string MinimizeLatency = "minimize_latency";
    public const string AtLeastAsFresh = "at_least_as_fresh";
    public const string FullyConsistent = "fully_consistent";

    public bool BypassCache => Mode is FullyConsistent or AtLeastAsFresh;
}

/// <summary>Facts about the subject that the decision point resolved once for all engines.</summary>
public sealed record SubjectFactsContracts(IReadOnlyList<string>? Groups = null, IReadOnlyList<string>? Roles = null);

/// <summary>Request from the decision point to one engine (POST /internal/v1/check).</summary>
public sealed record EngineCheckRequestContracts(
    AccessSubjectContracts Subject,
    AccessActionContracts Action,
    AccessResourceContracts Resource,
    Dictionary<string, JsonElement>? Context = null,
    SubjectFactsContracts? Facts = null,
    ConsistencyContracts? Consistency = null,
    bool Explain = false);

/// <summary>An action the enforcement point must (obligation) or should (advice) perform with the decision.</summary>
public sealed record ObligationContracts(string Id, Dictionary<string, JsonElement>? Arguments = null, bool Advice = false);

/// <summary>
/// One engine's answer. <see cref="Matched"/> names what produced it (role, group grant, policy/rule, relation path);
/// <see cref="Trace"/> is filled only when the request asked to explain.
/// </summary>
public sealed record EngineDecisionContracts(
    string Engine,
    Effect Effect,
    string? Reason = null,
    IReadOnlyList<string>? Matched = null,
    long? Revision = null,
    IReadOnlyList<ObligationContracts>? Obligations = null,
    IReadOnlyList<string>? Trace = null)
{
    public static EngineDecisionContracts NotApplicable(string engine, string reason, long? revision = null) =>
        new(engine, Effect.NotApplicable, reason, Revision: revision);

    public static EngineDecisionContracts Indeterminate(string engine, string reason) => new(engine, Effect.Indeterminate, reason);
}

public sealed record EngineBatchRequestContracts(IReadOnlyList<EngineCheckRequestContracts> Items);

public sealed record EngineBatchResponseContracts(IReadOnlyList<EngineDecisionContracts> Decisions);

/// <summary>Cursor-paged list.</summary>
public sealed record PageContracts<T>(IReadOnlyList<T> Items, string? NextCursor = null);

/// <summary>Revision token returned by writes (pass it back as <c>at_least_as_fresh</c>).</summary>
public sealed record WriteResultContracts(long Revision);
