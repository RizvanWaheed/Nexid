using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Totp.Domain;

/// <summary>Authenticator-app seed (encrypted at rest) with replay and brute-force protection state.</summary>
public sealed class TotpEnrollment : ITenantOwnedDomain
{
    public Guid UserId { get; set; }
    public Guid TenantId { get; set; }
    public required string SecretProtected { get; set; }
    public bool Enabled { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? EnabledAt { get; set; }
    /// <summary>Highest accepted time step: a code can never be used twice.</summary>
    public long LastUsedStep { get; set; }
    public int FailedAttempts { get; set; }
    public DateTimeOffset? LockedUntil { get; set; }
}
