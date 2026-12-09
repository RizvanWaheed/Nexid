namespace Nexid.Protocol.OAuth.Application.Contracts;

/// <summary>An initial access token without its value (shown only once, at creation).</summary>
public sealed record InitialAccessTokenViewContracts(Guid Id, string Name, DateTimeOffset CreatedAt, DateTimeOffset? ExpiresAt, int? MaxUses, int Uses,
    DateTimeOffset? RevokedAt, bool Usable);
