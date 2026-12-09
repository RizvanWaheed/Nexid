using Nexid.Common.SharedKernel;

namespace Nexid.Privacy.Domain;

/// <summary>
/// One answer of one user to one version of a purpose: the proof of consent (or of its withdrawal). Records are only added,
/// never changed; the latest record per purpose is the user's current choice.
/// </summary>
public sealed class ConsentRecord : ITenantOwnedDomain
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TenantId { get; set; }
    public Guid UserId { get; set; }
    public Guid PurposeId { get; set; }
    public required string PurposeKey { get; set; }
    public int PurposeVersion { get; set; }
    public bool Granted { get; set; }
    /// <summary><c>sign-in</c>, <c>account</c> or <c>admin</c>.</summary>
    public required string Source { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public DateTimeOffset RecordedAt { get; set; }
}
