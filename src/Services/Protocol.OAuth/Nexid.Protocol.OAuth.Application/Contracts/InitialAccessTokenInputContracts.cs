namespace Nexid.Protocol.OAuth.Application.Contracts;

/// <summary>A new initial access token (RFC 7591 §3): a name, and optionally an expiry and a number of registrations.</summary>
public sealed record InitialAccessTokenInputContracts(string Name, int? ExpiresInDays, int? MaxUses);
