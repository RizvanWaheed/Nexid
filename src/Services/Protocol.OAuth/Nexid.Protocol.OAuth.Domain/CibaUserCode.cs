using Nexid.Common.SharedKernel;

namespace Nexid.Protocol.OAuth.Domain;

/// <summary>
/// A code the user chose (CIBA <c>user_code</c>): clients configured to require it must send it, so only someone who
/// knows it can make approval requests reach this user's phone or inbox. Stored as a salted hash.
/// </summary>
public sealed class CibaUserCode : ITenantOwnedDomain
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TenantId { get; set; }
    public Guid UserId { get; set; }
    public required string CodeHash { get; set; }
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}
