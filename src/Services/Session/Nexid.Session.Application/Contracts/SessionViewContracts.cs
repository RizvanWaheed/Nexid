namespace Nexid.Session.Application.Contracts;

public sealed record SessionViewContracts(
    Guid Id,
    Guid UserId,
    string User,
    string UserName,
    DateTimeOffset CreatedAt,
    DateTimeOffset LastSeenAt,
    DateTimeOffset ExpiresAt,
    string? IpAddress,
    string? DeviceLabel,
    string? UserAgent,
    IReadOnlyList<string> AuthMethods,
    bool Persistent,
    bool Mfa,
    bool Current);
