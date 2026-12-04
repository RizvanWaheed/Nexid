using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Password.Domain;

/// <summary>The only place password hashes live (ASP.NET Core Identity PBKDF2 hasher format).</summary>
public sealed class PasswordCredential : ITenantOwnedDomain
{
    public Guid UserId { get; set; }
    public Guid TenantId { get; set; }
    public required string Hash { get; set; }
    public DateTimeOffset ChangedAt { get; set; }
    public int FailedAttempts { get; set; }
    public DateTimeOffset? LockoutEnd { get; set; }
}
