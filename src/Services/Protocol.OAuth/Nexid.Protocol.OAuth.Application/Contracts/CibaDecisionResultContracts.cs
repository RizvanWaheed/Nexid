namespace Nexid.Protocol.OAuth.Application.Contracts;

/// <summary>Whether an answer was recorded; otherwise the request was already answered or has expired.</summary>
public sealed record CibaDecisionResultContracts(bool Ok, string? Error = null);
