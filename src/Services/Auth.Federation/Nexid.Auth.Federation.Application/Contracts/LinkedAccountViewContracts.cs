namespace Nexid.Auth.Federation.Application.Contracts;

public sealed record LinkedAccountViewContracts(Guid Id, Guid ProviderId, string Provider, string? Email, DateTimeOffset CreatedAt, DateTimeOffset? LastUsedAt);
