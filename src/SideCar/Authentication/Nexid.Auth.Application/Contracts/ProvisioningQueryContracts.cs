namespace Nexid.Auth.Contracts;

/// <summary>Conjunction of conditions with 1-based paging (SCIM startIndex/count).</summary>
public sealed record ProvisioningQueryContracts(IReadOnlyList<ProvisioningConditionContracts> Conditions, int StartIndex, int Count);
