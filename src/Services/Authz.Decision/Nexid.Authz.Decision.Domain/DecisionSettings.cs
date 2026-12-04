using Nexid.Authz.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Authz.Decision.Domain;

public enum DecisionLogMode
{
    Off = 0,
    Denies = 1,
    All = 2,
}

/// <summary>Per-tenant settings of the decision point.</summary>
public sealed class DecisionSettings : ITenantOwnedDomain
{
    public static readonly IReadOnlyList<string> DefaultEngineOrder = ["abac", "rbac", "groups", "rebac"];

    public Guid TenantId { get; set; }

    /// <summary>Engines used when no binding matches.</summary>
    public List<string> DefaultEngines { get; set; } = [.. DefaultEngineOrder];

    public CombiningAlgorithm DefaultAlgorithm { get; set; } = CombiningAlgorithm.DenyOverrides;
    public DecisionLogMode Logging { get; set; } = DecisionLogMode.Denies;

    /// <summary>Seconds a Permit/Deny may be served from the decision cache (0 = off). Bounds staleness after engine writes.</summary>
    public int CacheSeconds { get; set; }

    public int LogRetentionDays { get; set; } = 30;
    public DateTimeOffset? UpdatedAt { get; set; }

    public static DecisionSettings Defaults() => new();
}
