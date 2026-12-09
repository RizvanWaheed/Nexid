using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Otp.Domain;

/// <summary>
/// A request waiting for approval on one of the user's registered phones: a sign-in (second factor), or a client's
/// backchannel authentication request (CIBA), which the OAuth service owns and is told the answer of.
/// </summary>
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

    /// <summary><see cref="KindSignIn"/> or <see cref="KindCiba"/>.</summary>
    public string Kind { get; set; } = KindSignIn;

    /// <summary>CIBA: the OAuth service's request id, to which the answer is reported.</summary>
    public Guid? ExternalId { get; set; }

    /// <summary>CIBA: what the phone shows — the client's name, the binding message and what is asked (JSON).</summary>
    public string? Context { get; set; }

    public const string KindSignIn = "signin";
    public const string KindCiba = "ciba";
}
