using Nexid.Common.SharedKernel;

namespace Nexid.Protocol.OAuth.Domain;

/// <summary>
/// RFC 7591 §3 initial access token: lets the bearer register clients in this organisation. Issued by administrators,
/// shown once, stored as a hash; may expire and may be limited to a number of registrations.
/// </summary>
public sealed class InitialAccessToken : ITenantOwnedDomain
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TenantId { get; set; }
    public required string Name { get; set; }
    public required string TokenHash { get; set; }
    public DateTimeOffset? ExpiresAt { get; set; }

    /// <summary>Most registrations it allows; null: unlimited.</summary>
    public int? MaxUses { get; set; }

    public int Uses { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? RevokedAt { get; set; }

    public bool IsUsable(DateTimeOffset now) => RevokedAt is null && (ExpiresAt is null || ExpiresAt > now) && (MaxUses is null || Uses < MaxUses);
}
