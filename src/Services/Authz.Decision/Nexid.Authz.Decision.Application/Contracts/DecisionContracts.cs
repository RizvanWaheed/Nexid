using Nexid.Authz.Decision.Domain;
using Nexid.Authz.SharedKernel;

namespace Nexid.Authz.Decision.Application.Contracts;

/// <summary>Create or replace a binding. <c>resourceType</c>/<c>action</c> default to <c>*</c>.</summary>
public sealed record BindingInputContracts(string Name, IReadOnlyList<string> Engines, CombiningAlgorithm Algorithm = CombiningAlgorithm.DenyOverrides,
    string? ResourceType = null, string? Action = null, string? Description = null, int? Version = null);

public sealed record BindingViewContracts(Guid Id, string Name, string ResourceType, string Action, IReadOnlyList<string> Engines, CombiningAlgorithm Algorithm,
    string? Description, int Version, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt)
{
    public static BindingViewContracts From(EngineBinding b) =>
        new(b.Id, b.Name, b.ResourceType, b.Action, b.Engines, b.Algorithm, b.Description, b.Version, b.CreatedAt, b.UpdatedAt);
}

/// <summary>Which binding a request would use (GET <c>/v1/decision/bindings/resolve?resourceType=&amp;action=</c>).</summary>
public sealed record ResolvedBindingViewContracts(string Name, IReadOnlyList<string> Engines, CombiningAlgorithm Algorithm);

public sealed record DecisionSettingsInputContracts(IReadOnlyList<string> DefaultEngines, CombiningAlgorithm DefaultAlgorithm, DecisionLogMode Logging,
    int CacheSeconds = 0, int LogRetentionDays = 30);

public sealed record DecisionSettingsViewContracts(IReadOnlyList<string> DefaultEngines, CombiningAlgorithm DefaultAlgorithm, DecisionLogMode Logging,
    int CacheSeconds, int LogRetentionDays, DateTimeOffset? UpdatedAt)
{
    public static DecisionSettingsViewContracts From(DecisionSettings s) =>
        new(s.DefaultEngines, s.DefaultAlgorithm, s.Logging, s.CacheSeconds, s.LogRetentionDays, s.UpdatedAt);
}

public sealed record DecisionLogFilterContracts(string? Subject = null, string? Resource = null, string? Action = null, bool? Allowed = null,
    DateTimeOffset? From = null, DateTimeOffset? To = null);

public sealed record DecisionRecordViewContracts(Guid Id, DateTimeOffset At, string Subject, string Action, string Resource, bool Allowed, Effect Effect,
    string Binding, string Engines, string Caller, double DurationMs, bool Cached, string? TraceId)
{
    public static DecisionRecordViewContracts From(DecisionRecord r) =>
        new(r.Id, r.At, r.Subject, r.Action, r.Resource, r.Allowed, r.Effect, r.Binding, r.Engines, r.Caller, r.DurationMs, r.Cached, r.TraceId);
}
