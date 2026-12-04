namespace Nexid.Protocol.Scim.Application.Contracts;

public sealed record ScimClientViewContracts(Guid Id, string Name, string TokenHint, bool Enabled, DateTimeOffset CreatedAt, DateTimeOffset? ExpiresAt, DateTimeOffset? LastUsedAt,
    string BaseUrl);
