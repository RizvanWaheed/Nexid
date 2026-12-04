namespace Nexid.Protocol.WsFederation.Application.Contracts;

/// <summary>A released claim keyed by its claim-type URI.</summary>
public sealed record WsFedClaimContracts(string Type, IReadOnlyList<string> Values);
