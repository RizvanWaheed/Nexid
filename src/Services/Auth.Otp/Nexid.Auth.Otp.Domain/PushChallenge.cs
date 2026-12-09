using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Otp.Domain;

/// <summary>A sign-in waiting for approval on one of the user's registered phones.</summary>
public sealed class PushChallenge : ITenantOwnedDomain
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TenantId { get; set; }
    public Guid UserId { get; set; }
    public Guid PendingId { get; set; }
    /// <summary>Two-digit number shown in the browser; with number matching the user picks it on the phone.</summary>
    public int Number { get; set; }
    public bool NumberMatching { get; set; }
    public PushChallengeStatus Status { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? RespondedAt { get; set; }
    public Guid? DeviceId { get; set; }
    /// <summary>Set when the browser exchanged the approval for an assertion: an approval is used once.</summary>
    public DateTimeOffset? RedeemedAt { get; set; }
}
