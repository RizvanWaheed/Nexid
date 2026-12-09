namespace Nexid.Protocol.OAuth.Application.Contracts;

/// <summary>A token just created: its value is in this answer only.</summary>
public sealed record InitialAccessTokenCreatedContracts(InitialAccessTokenViewContracts Token, string Value);
