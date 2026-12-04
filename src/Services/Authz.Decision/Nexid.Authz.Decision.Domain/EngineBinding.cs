using Nexid.Authz.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Authz.Decision.Domain;

/// <summary>
/// Which engines decide requests on a resource type (and optionally one action), and how their effects combine.
/// <c>*</c> matches any type or action; the most specific binding wins (type+action, type, action, default).
/// </summary>
public sealed class EngineBinding : ITenantOwnedDomain
{
    public const string Any = "*";

    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TenantId { get; set; }
    public required string Name { get; set; }
    public string ResourceType { get; set; } = Any;
    public string Action { get; set; } = Any;

    /// <summary>Engine names (<c>abac</c>, <c>rbac</c>, <c>groups</c>, <c>rebac</c>) in evaluation order.</summary>
    public List<string> Engines { get; set; } = [];

    public CombiningAlgorithm Algorithm { get; set; } = CombiningAlgorithm.DenyOverrides;
    public string? Description { get; set; }
    public int Version { get; set; } = 1;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    /// <summary>0 = no match; higher is more specific.</summary>
    public int Specificity(string resourceType, string action)
    {
        var typeMatch = ResourceType == Any || string.Equals(ResourceType, resourceType, StringComparison.Ordinal);
        var actionMatch = Action == Any || string.Equals(Action, action, StringComparison.Ordinal);
        if (!typeMatch || !actionMatch) return 0;
        return 1 + (ResourceType != Any ? 2 : 0) + (Action != Any ? 1 : 0);
    }
}
