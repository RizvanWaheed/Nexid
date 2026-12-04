namespace Nexid.Protocol.OAuth.Application.Contracts;

/// <summary>Facts of a stored grant (authorization code, refresh token or device code) being redeemed.</summary>
public sealed record GrantContextContracts(string ClientId, Guid UserId, string? SessionId, IReadOnlyList<string> Amr, IReadOnlyList<string> Scopes, bool IsRefresh);
