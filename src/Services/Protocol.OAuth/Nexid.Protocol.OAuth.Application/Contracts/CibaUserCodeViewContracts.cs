namespace Nexid.Protocol.OAuth.Application.Contracts;

/// <summary>Whether the user has set a CIBA user code (its value is never shown again).</summary>
public sealed record CibaUserCodeViewContracts(bool IsSet, DateTimeOffset? UpdatedAt);
