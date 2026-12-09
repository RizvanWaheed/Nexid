namespace Nexid.Protocol.OAuth.Application.Contracts;

/// <summary>A client that registered itself (<c>dynamic</c>) or is identified by its metadata document (<c>cimd</c>).</summary>
public sealed record SelfRegisteredClientViewContracts(Guid ApplicationId, string ClientId, string? Name, string Source, IReadOnlyList<string> RedirectUris,
    string? SoftwareId, DateTimeOffset CreatedAt, DateTimeOffset? LastUsedAt, DateTimeOffset ExpiresAt);
