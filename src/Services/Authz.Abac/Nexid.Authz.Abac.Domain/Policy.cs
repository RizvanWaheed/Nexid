using System.Text.Json;
using Nexid.Authz.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Authz.Abac.Domain;

/// <summary>
/// An ABAC policy (XACML-style): a target selects the requests it speaks about (resource types, actions and an optional
/// condition); its rules each permit or deny when their condition holds; <see cref="Algorithm"/> combines the rules.
/// </summary>
public sealed class Policy : ITenantOwnedDomain
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }

    /// <summary>Unique slug, e.g. <c>finance-business-hours</c>.</summary>
    public required string Name { get; set; }
    public string? Description { get; set; }
    public bool Enabled { get; set; } = true;

    /// <summary>Lower runs first; matters for the first-applicable algorithm and for traces.</summary>
    public int Priority { get; set; } = 100;

    /// <summary>Resource types the policy applies to; empty = all.</summary>
    public List<string> ResourceTypes { get; set; } = [];

    /// <summary>Actions the policy applies to; empty = all.</summary>
    public List<string> Actions { get; set; } = [];

    /// <summary>Optional NAEL condition that must also hold for the policy to apply.</summary>
    public string? Condition { get; set; }

    public CombiningAlgorithm Algorithm { get; set; } = CombiningAlgorithm.DenyOverrides;

    public List<PolicyRule> Rules { get; set; } = [];

    /// <summary>Incremented on every update.</summary>
    public int Version { get; set; } = 1;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

/// <summary>One rule: <see cref="Effect"/> when <see cref="Condition"/> holds (no condition = always).</summary>
public sealed class PolicyRule
{
    public required string Id { get; set; }
    public string? Description { get; set; }
    public Effect Effect { get; set; } = Effect.Permit;
    public string? Condition { get; set; }
    public List<ObligationSpec> Obligations { get; set; } = [];
}

/// <summary>
/// An obligation (must be enforced) or advice (may be ignored) returned with the decision when the rule's effect is
/// the final effect, e.g. <c>{"id":"mask_fields","arguments":{"fields":["iban"]}}</c> or <c>{"id":"require_mfa","advice":false}</c>.
/// </summary>
public sealed class ObligationSpec
{
    public required string Id { get; set; }
    public bool Advice { get; set; }
    /// <summary>Arguments as JSON text (kept verbatim and returned to the enforcement point).</summary>
    public string? ArgumentsJson { get; set; }

    public Dictionary<string, JsonElement>? Arguments() =>
        string.IsNullOrWhiteSpace(ArgumentsJson) ? null : JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(ArgumentsJson);
}

/// <summary>Tenant-wide ABAC settings.</summary>
public sealed class AbacSettings : ITenantOwnedDomain
{
    public Guid TenantId { get; set; }
    /// <summary>How the effects of applicable policies combine (default deny-overrides).</summary>
    public CombiningAlgorithm PolicyAlgorithm { get; set; } = CombiningAlgorithm.DenyOverrides;
    public DateTimeOffset UpdatedAt { get; set; }
}

public enum AttributeCategory
{
    Subject = 0,
    Resource = 1,
    Action = 2,
    Context = 3,
    Env = 4,
}

public enum AttributeType
{
    String = 0,
    Number = 1,
    Bool = 2,
    List = 3,
    Timestamp = 4,
    Map = 5,
}

/// <summary>Catalogue entry documenting an attribute policies may use (<c>subject.department</c>: string, from the token).</summary>
public sealed class AttributeDefinition : ITenantOwnedDomain
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }
    public AttributeCategory Category { get; set; }
    /// <summary>Path below the category, e.g. <c>department</c> or <c>address.country</c>.</summary>
    public required string Name { get; set; }
    public AttributeType Type { get; set; }
    public string? Description { get; set; }
    /// <summary>Where the value comes from (request, attribute store, Nexid token claim …), for documentation.</summary>
    public string? Source { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public string Path => $"{Category.ToString().ToLowerInvariant()}.{Name}";
}

/// <summary>
/// Attribute store (policy information point): attributes of a subject (<c>user:7c1e…</c>) or resource
/// (<c>document:q3-report</c>) kept here, merged under the attributes passed in the request.
/// </summary>
public sealed class AttributeRecord : ITenantOwnedDomain
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }
    /// <summary><c>type:id</c> of the subject or resource.</summary>
    public required string Key { get; set; }
    /// <summary>JSON object of attributes.</summary>
    public required string AttributesJson { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public required string UpdatedBy { get; set; }
}
