using System.Text.Json;
using Nexid.Authz.Abac.Domain;
using Nexid.Authz.Contracts;
using Nexid.Authz.SharedKernel;

namespace Nexid.Authz.Abac.Application.Contracts;

public sealed record ObligationInputContracts(string Id, bool Advice = false, Dictionary<string, JsonElement>? Arguments = null);

public sealed record RuleInputContracts(string Id, Effect Effect, string? Condition = null, string? Description = null, IReadOnlyList<ObligationInputContracts>? Obligations = null);

public sealed record PolicyInputContracts(
    string Name,
    IReadOnlyList<RuleInputContracts> Rules,
    string? Description = null,
    bool Enabled = true,
    int Priority = 100,
    IReadOnlyList<string>? ResourceTypes = null,
    IReadOnlyList<string>? Actions = null,
    string? Condition = null,
    CombiningAlgorithm Algorithm = CombiningAlgorithm.DenyOverrides);

public sealed record PolicyViewContracts(string Name, string? Description, bool Enabled, int Priority, IReadOnlyList<string> ResourceTypes,
    IReadOnlyList<string> Actions, string? Condition, CombiningAlgorithm Algorithm, IReadOnlyList<RuleInputContracts> Rules, int Version,
    IReadOnlyList<string> References, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);

public sealed record SettingsInputContracts(CombiningAlgorithm PolicyAlgorithm);

public sealed record SettingsViewContracts(CombiningAlgorithm PolicyAlgorithm, DateTimeOffset? UpdatedAt);

public sealed record AttributeDefinitionInputContracts(AttributeCategory Category, string Name, AttributeType Type, string? Description = null, string? Source = null);

public sealed record AttributeDefinitionViewContracts(Guid Id, string Path, AttributeCategory Category, string Name, AttributeType Type, string? Description,
    string? Source, IReadOnlyList<string> UsedBy);

public sealed record AttributeRecordInputContracts(Dictionary<string, JsonElement> Attributes);

public sealed record AttributeRecordViewContracts(string Key, Dictionary<string, JsonElement> Attributes, DateTimeOffset UpdatedAt, string UpdatedBy);

/// <summary>Evaluate a request against the saved policies, optionally with one unsaved policy added (or replacing the saved one of the same name).</summary>
public sealed record TestPolicyRequestContracts(EngineCheckRequestContracts Request, PolicyInputContracts? Policy = null);

public sealed record TestPolicyResponseContracts(EngineDecisionContracts Decision, IReadOnlyList<PolicyOutcome> Policies, Dictionary<string, object?> Variables);
