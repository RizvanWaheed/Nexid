using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Otp.Domain;

/// <summary>
/// A phone registered for push approval. The app holds a P-256 private key; Nexid keeps its public key and verifies the
/// signature of every request the device makes. The push token (FCM/APNs) is optional: without it the app polls.
/// </summary>
public sealed class PushDevice : ITenantOwnedDomain
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TenantId { get; set; }
    public Guid UserId { get; set; }
    public required string Name { get; set; }
    /// <summary><c>android</c>, <c>ios</c> or <c>other</c>.</summary>
    public required string Platform { get; set; }
    /// <summary>SubjectPublicKeyInfo (DER, base64) of the device's P-256 key.</summary>
    public required string PublicKey { get; set; }
    public string? PushTokenProtected { get; set; }
    /// <summary>Highest request timestamp accepted (Unix milliseconds): a signed request cannot be replayed.</summary>
    public long LastTimestamp { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? LastUsedAt { get; set; }
}
